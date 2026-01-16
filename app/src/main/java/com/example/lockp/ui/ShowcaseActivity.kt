package com.example.lockp.ui

import android.app.Activity
import android.app.NotificationChannel
import android.app.NotificationManager
import android.content.Intent
import android.os.Build
import android.os.Bundle
import android.widget.Button
import android.widget.Toast
import androidx.core.app.NotificationCompat
import com.example.lockp.R
import com.example.lockp.controller.LockController
import com.example.lockp.storage.PaymentScheduleManager
import com.example.lockp.storage.SecureStorage

/**
 * Showcase Activity - Demo mode for showing app to potential clients
 * Easy navigation through all features without actual enrollment
 * This is the main launcher activity for demo purposes
 */
class ShowcaseActivity : Activity() {
    
    private lateinit var storage: SecureStorage
    private lateinit var lockController: LockController
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_showcase)
        
        try {
            storage = SecureStorage(this)
            lockController = LockController(this)
            
            setupShowcaseMode()
            setupButtons()
            createNotificationChannel()
        } catch (e: Exception) {
            Toast.makeText(this, "Error: ${e.message}", Toast.LENGTH_LONG).show()
            e.printStackTrace()
        }
    }
    
    private fun setupShowcaseMode() {
        // Enable demo mode
        lockController.setDemoMode(true)
        
        // Create dummy data for showcase
        storage.setDeviceId("DEMO_DEVICE_001")
        
        // Create sample payment schedule
        createSamplePaymentSchedule()
        
        Toast.makeText(this, "🎬 Showcase Mode - All Features Available", Toast.LENGTH_LONG).show()
    }
    
    private fun setupButtons() {
        findViewById<Button>(R.id.btn_show_enrollment).setOnClickListener {
            showEnrollment()
        }
        
        findViewById<Button>(R.id.btn_show_dashboard).setOnClickListener {
            showDashboard()
        }
        
        findViewById<Button>(R.id.btn_show_payment_schedule).setOnClickListener {
            showPaymentSchedule()
        }
        
        findViewById<Button>(R.id.btn_show_sync).setOnClickListener {
            showSync()
        }
        
        findViewById<Button>(R.id.btn_show_lock_screen).setOnClickListener {
            showLockScreen()
        }
        
        findViewById<Button>(R.id.btn_show_manual_unlock).setOnClickListener {
            showManualUnlock()
        }
        
        findViewById<Button>(R.id.btn_simulate_reminder).setOnClickListener {
            simulateReminder()
        }
        
        findViewById<Button>(R.id.btn_simulate_lock).setOnClickListener {
            simulateLock()
        }
        
        findViewById<Button>(R.id.btn_exit_showcase).setOnClickListener {
            exitShowcase()
        }
    }
    
    private fun showEnrollment() {
        Toast.makeText(this, "📱 Showing Enrollment Screen", Toast.LENGTH_SHORT).show()
        val intent = Intent(this, EnrollmentActivity::class.java)
        intent.putExtra("SHOWCASE_MODE", true)
        startActivity(intent)
    }
    
    private fun showDashboard() {
        Toast.makeText(this, "📊 Showing Dashboard", Toast.LENGTH_SHORT).show()
        val intent = Intent(this, DashboardActivity::class.java)
        intent.putExtra("DEMO_MODE", true)
        intent.putExtra("SHOWCASE_MODE", true)
        startActivity(intent)
    }
    
    private fun showPaymentSchedule() {
        Toast.makeText(this, "💰 Showing Payment Schedule", Toast.LENGTH_SHORT).show()
        val intent = Intent(this, PaymentScheduleActivity::class.java)
        intent.putExtra("SHOWCASE_MODE", true)
        startActivity(intent)
    }
    
    private fun showLockScreen() {
        Toast.makeText(this, "🔒 Showing Lock Screen", Toast.LENGTH_SHORT).show()
        
        // Simulate lock
        storage.setLockState(true)
        storage.setLockReason("Payment #2 overdue\nDue: Mar 15, 2026\nAmount: $500.00")
        storage.setPaymentDueDate("Mar 15, 2026")
        
        val intent = Intent(this, LockScreenActivity::class.java)
        intent.putExtra("SHOWCASE_MODE", true)
        startActivity(intent)
    }
    
    private fun showManualUnlock() {
        Toast.makeText(this, "🔓 Showing Manual Unlock", Toast.LENGTH_SHORT).show()
        val intent = Intent(this, ManualUnlockActivity::class.java)
        intent.putExtra("SHOWCASE_MODE", true)
        startActivity(intent)
    }
    
    private fun showSync() {
        Toast.makeText(this, "🔄 Showing Sync Screen", Toast.LENGTH_SHORT).show()
        val intent = Intent(this, SyncActivity::class.java)
        startActivity(intent)
    }
    
    private fun simulateReminder() {
        Toast.makeText(this, "⏰ Simulating Payment Reminder", Toast.LENGTH_LONG).show()
        
        try {
            // Show notification
            val notificationManager = getSystemService(NOTIFICATION_SERVICE) as NotificationManager
            val notification = NotificationCompat.Builder(this, "payment_reminders")
                .setSmallIcon(R.drawable.ic_launcher_foreground)
                .setContentTitle("⚠️ Payment Reminder")
                .setContentText("Payment #2 due in 5 days - $500.00")
                .setStyle(NotificationCompat.BigTextStyle()
                    .bigText("Your next payment is approaching!\n\n" +
                            "Payment #2\n" +
                            "Due in: 5 days\n" +
                            "Amount: $500.00\n\n" +
                            "Please make payment to avoid phone lock."))
                .setPriority(NotificationCompat.PRIORITY_HIGH)
                .setAutoCancel(true)
                .build()
            
            notificationManager.notify(9001, notification)
        } catch (e: Exception) {
            Toast.makeText(this, "Notification demo: Payment due in 5 days", Toast.LENGTH_LONG).show()
        }
    }
    
    private fun simulateLock() {
        Toast.makeText(this, "🔒 Simulating Phone Lock", Toast.LENGTH_SHORT).show()
        showLockScreen()
    }
    
    private fun exitShowcase() {
        // Clean up demo data
        storage.setLockState(false)
        storage.setLockReason(null)
        storage.setPaymentDueDate(null)
        
        Toast.makeText(this, "👋 Exiting Showcase Mode", Toast.LENGTH_SHORT).show()
        finish()
    }
    
    private fun createSamplePaymentSchedule() {
        try {
            val sampleSchedule = """
            {
              "deviceId": "DEMO_DEVICE_001",
              "customerId": "DEMO_CUSTOMER",
              "customerName": "John Doe (Demo)",
              "phoneModel": "Samsung Galaxy A14",
              "phonePrice": 5000.00,
              "downPayment": 500.00,
              "totalAmount": 4500.00,
              "installmentAmount": 500.00,
              "numberOfPayments": 9,
              "startDate": "2026-01-15",
              "payments": [
                {
                  "paymentNumber": 1,
                  "dueDate": "2026-02-15",
                  "amount": 500.00,
                  "status": "paid",
                  "paidDate": "2026-02-14"
                },
                {
                  "paymentNumber": 2,
                  "dueDate": "2026-03-15",
                  "amount": 500.00,
                  "status": "pending"
                },
                {
                  "paymentNumber": 3,
                  "dueDate": "2026-04-15",
                  "amount": 500.00,
                  "status": "pending"
                }
              ]
            }
            """.trimIndent()
            
            val paymentSchedule = PaymentScheduleManager(this)
            paymentSchedule.saveSchedule(sampleSchedule)
        } catch (e: Exception) {
            // Ignore if payment schedule fails - not critical for demo
            e.printStackTrace()
        }
    }
    
    private fun createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            try {
                val channel = NotificationChannel(
                    "payment_reminders",
                    "Payment Reminders",
                    NotificationManager.IMPORTANCE_HIGH
                ).apply {
                    description = "Notifications for upcoming payment due dates"
                }
                
                val notificationManager = getSystemService(NotificationManager::class.java)
                notificationManager.createNotificationChannel(channel)
            } catch (e: Exception) {
                // Ignore notification channel errors
                e.printStackTrace()
            }
        }
    }
    
    override fun onResume() {
        super.onResume()
        // Unlock if returning from lock screen demo
        storage.setLockState(false)
    }
}
