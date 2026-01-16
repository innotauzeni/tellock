package com.example.lockp.service

import android.app.AlarmManager
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.os.Build
import android.os.IBinder
import android.util.Log
import androidx.core.app.NotificationCompat
import com.example.lockp.R
import com.example.lockp.api.ApiClient
import com.example.lockp.api.models.CheckInRequest
import com.example.lockp.controller.LockController
import com.example.lockp.storage.PaymentScheduleManager
import com.example.lockp.storage.SecureStorage
import com.example.lockp.sync.SyncManager
import org.json.JSONObject
import java.text.SimpleDateFormat
import java.util.*

/**
 * Auto Lock Service - Automatically checks payment dates and locks phone
 * HYBRID MODE: Uses API when online, falls back to local file when offline
 */
class AutoLockService : Service() {
    
    private lateinit var paymentSchedule: PaymentScheduleManager
    private lateinit var lockController: LockController
    private lateinit var storage: SecureStorage
    private lateinit var syncManager: SyncManager
    private lateinit var apiClient: ApiClient
    
    override fun onCreate() {
        super.onCreate()
        paymentSchedule = PaymentScheduleManager(this)
        lockController = LockController(this)
        storage = SecureStorage(this)
        syncManager = SyncManager(this)
        apiClient = ApiClient(this)
        
        createNotificationChannel()
    }
    
    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        Log.d(TAG, "Auto lock service started - checking payment status")
        
        // Check payment status (online or offline)
        checkPaymentAndLock()
        
        // Schedule next check
        scheduleNextCheck(this)
        
        return START_STICKY
    }
    
    /**
     * Check payment status - HYBRID MODE
     * 1. Try online check first (if internet available)
     * 2. Fall back to local file if offline
     */
    private fun checkPaymentAndLock() {
        try {
            // Skip if already locked
            if (lockController.isDeviceLocked()) {
                Log.d(TAG, "Device already locked")
                return
            }
            
            // Try online check first
            if (syncManager.isOnline()) {
                Log.d(TAG, "Online - checking with server")
                checkPaymentOnline()
            } else {
                Log.d(TAG, "Offline - checking local schedule")
                checkPaymentOffline()
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error checking payment status", e)
            // Fall back to offline check
            checkPaymentOffline()
        }
    }
    
    /**
     * Check payment status ONLINE (preferred method)
     */
    private fun checkPaymentOnline() {
        try {
            val deviceId = storage.getDeviceId() ?: return
            
            // Perform check-in to get latest status
            val request = CheckInRequest(
                deviceId = deviceId,
                timestamp = System.currentTimeMillis(),
                isLocked = false,
                appVersion = "1.0.0"
            )
            
            val response = apiClient.checkIn(request)
            
            // Update local schedule with latest data
            try {
                val scheduleJson = apiClient.getPaymentSchedule(deviceId)
                paymentSchedule.saveSchedule(scheduleJson)
                Log.d(TAG, "Payment schedule updated from server")
            } catch (e: Exception) {
                Log.w(TAG, "Could not update schedule from server", e)
            }
            
            // Check if server sent lock command
            if (response.commandType == "LOCK") {
                Log.w(TAG, "Server sent LOCK command")
                lockController.lockDevice(
                    response.reason ?: "Payment overdue",
                    response.paymentDueDate ?: ""
                )
                return
            }
            
            // Also check local schedule for safety
            checkPaymentOffline()
            
        } catch (e: Exception) {
            Log.e(TAG, "Online check failed, falling back to offline", e)
            checkPaymentOffline()
        }
    }
    
    /**
     * Check payment status OFFLINE (fallback method)
     */
    private fun checkPaymentOffline() {
        try {
            // Check if payment schedule exists
            if (!paymentSchedule.hasSchedule()) {
                Log.w(TAG, "No payment schedule found - cannot check")
                return
            }
            
            val nextPayment = paymentSchedule.getNextPaymentDue()
            
            if (nextPayment == null) {
                Log.d(TAG, "No pending payments found")
                return
            }
            
            val daysUntil = paymentSchedule.getDaysUntilNextPayment() ?: 0
            
            // Show reminder notification 5 days before due date
            if (daysUntil in 1..5) {
                showPaymentReminderNotification(nextPayment.paymentNumber, daysUntil, nextPayment.amount)
            }
            
            // Lock if payment is overdue
            if (nextPayment.isOverdue) {
                val dateFormat = SimpleDateFormat("MMM dd, yyyy", Locale.US)
                val dueDateStr = dateFormat.format(Date(nextPayment.dueDate))
                
                val reason = "Payment #${nextPayment.paymentNumber} overdue\n" +
                           "Due: $dueDateStr\n" +
                           "Amount: $${String.format("%.2f", nextPayment.amount)}"
                
                Log.w(TAG, "PAYMENT OVERDUE - LOCKING DEVICE: $reason")
                
                // LOCK THE DEVICE
                lockController.lockDevice(reason, dueDateStr)
                
                // Show notification
                showPaymentOverdueNotification(nextPayment.paymentNumber, nextPayment.amount)
            } else {
                Log.d(TAG, "Payment check OK - $daysUntil days until next payment")
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error checking payment status offline", e)
        }
    }
    
    /**
     * Show payment reminder notification (5 days before due)
     */
    private fun showPaymentReminderNotification(paymentNumber: Int, daysLeft: Int, amount: Double) {
        val notificationManager = getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
        
        val notification = NotificationCompat.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.drawable.ic_launcher_foreground)
            .setContentTitle("⚠️ Payment Reminder")
            .setContentText("Payment #$paymentNumber due in $daysLeft days - $${"%.2f".format(amount)}")
            .setStyle(NotificationCompat.BigTextStyle()
                .bigText("Your next payment is approaching!\n\n" +
                        "Payment #$paymentNumber\n" +
                        "Due in: $daysLeft days\n" +
                        "Amount: $${"%.2f".format(amount)}\n\n" +
                        "Please make payment to avoid phone lock."))
            .setPriority(NotificationCompat.PRIORITY_HIGH)
            .setAutoCancel(true)
            .build()
        
        notificationManager.notify(REMINDER_NOTIFICATION_ID, notification)
        Log.i(TAG, "Payment reminder notification shown: $daysLeft days left")
    }
    
    /**
     * Show payment overdue notification
     */
    private fun showPaymentOverdueNotification(paymentNumber: Int, amount: Double) {
        val notificationManager = getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
        
        val notification = NotificationCompat.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.drawable.ic_launcher_foreground)
            .setContentTitle("🔒 Phone Locked - Payment Overdue")
            .setContentText("Payment #$paymentNumber is overdue - $${"%.2f".format(amount)}")
            .setStyle(NotificationCompat.BigTextStyle()
                .bigText("Your phone has been locked due to overdue payment.\n\n" +
                        "Payment #$paymentNumber\n" +
                        "Amount: $${"%.2f".format(amount)}\n\n" +
                        "Please make payment to unlock your phone.\n" +
                        "Visit our shop if you need assistance."))
            .setPriority(NotificationCompat.PRIORITY_MAX)
            .setAutoCancel(false)
            .build()
        
        notificationManager.notify(OVERDUE_NOTIFICATION_ID, notification)
        Log.i(TAG, "Payment overdue notification shown")
    }
    
    /**
     * Create notification channel (Android 8.0+)
     */
    private fun createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(
                CHANNEL_ID,
                "Payment Reminders",
                NotificationManager.IMPORTANCE_HIGH
            ).apply {
                description = "Payment due date reminders and notifications"
            }
            
            val notificationManager = getSystemService(NotificationManager::class.java)
            notificationManager.createNotificationChannel(channel)
        }
    }
    
    override fun onBind(intent: Intent?): IBinder? = null
    
    companion object {
        private const val TAG = "AutoLockService"
        private const val CHECK_INTERVAL = AlarmManager.INTERVAL_HOUR // Check every hour
        private const val CHANNEL_ID = "payment_reminders"
        private const val REMINDER_NOTIFICATION_ID = 1001
        private const val OVERDUE_NOTIFICATION_ID = 1002
        
        /**
         * Schedule automatic payment checks
         * Runs every hour to check if payment is overdue
         */
        fun scheduleNextCheck(context: Context) {
            val alarmManager = context.getSystemService(Context.ALARM_SERVICE) as AlarmManager
            val intent = Intent(context, AutoLockService::class.java)
            val pendingIntent = PendingIntent.getService(
                context,
                0,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )
            
            // Schedule next check in 1 hour
            val triggerTime = System.currentTimeMillis() + CHECK_INTERVAL
            
            alarmManager.setExactAndAllowWhileIdle(
                AlarmManager.RTC_WAKEUP,
                triggerTime,
                pendingIntent
            )
            
            Log.d(TAG, "Next auto-check scheduled in 1 hour")
        }
        
        /**
         * Start the auto-lock service
         */
        fun start(context: Context) {
            val intent = Intent(context, AutoLockService::class.java)
            context.startService(intent)
            Log.i(TAG, "Auto-lock service started")
        }
        
        /**
         * Perform immediate check
         */
        fun checkNow(context: Context) {
            val intent = Intent(context, AutoLockService::class.java)
            context.startService(intent)
        }
    }
}
