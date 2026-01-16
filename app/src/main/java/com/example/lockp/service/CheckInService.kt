package com.example.lockp.service

import android.app.AlarmManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.os.IBinder
import android.os.SystemClock
import android.util.Log
import com.example.lockp.api.ApiClient
import com.example.lockp.api.models.CheckInRequest
import com.example.lockp.storage.SecureStorage

/**
 * Check-In Service - Periodically checks in with server for commands
 */
class CheckInService : Service() {
    
    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        Log.i(TAG, "Check-in service started")
        
        // Perform check-in in background thread
        Thread {
            try {
                performCheckIn()
            } catch (e: Exception) {
                Log.e(TAG, "Check-in failed", e)
            } finally {
                stopSelf(startId)
            }
        }.start()
        
        return START_NOT_STICKY
    }
    
    override fun onBind(intent: Intent?): IBinder? = null
    
    /**
     * Perform check-in with server
     */
    private fun performCheckIn() {
        val storage = SecureStorage(this)
        
        // Check if device is registered
        if (!storage.isDeviceRegistered()) {
            Log.w(TAG, "Device not registered - skipping check-in")
            return
        }
        
        try {
            // Prepare check-in request
            val request = CheckInRequest(
                deviceId = storage.getDeviceId(),
                timestamp = System.currentTimeMillis(),
                isLocked = storage.isLocked(),
                appVersion = "1.0.0" // App version
            )
            
            // Send check-in
            val apiClient = ApiClient(this)
            val command = apiClient.checkIn(request)
            
            // Update last check-in time
            storage.setLastCheckIn(System.currentTimeMillis())
            
            // Process command
            processCommand(command)
            
            Log.i(TAG, "Check-in successful")
            
        } catch (e: Exception) {
            Log.e(TAG, "Check-in error", e)
        }
    }
    
    /**
     * Process command from server
     */
    private fun processCommand(command: com.example.lockp.api.models.CommandResponse) {
        if (command.commandType == "NONE") {
            return
        }
        
        Log.i(TAG, "Processing command: ${command.commandType}")
        
        CommandExecutorService.executeCommand(this, command)
    }
    
    companion object {
        private const val TAG = "CheckInService"
        private const val CHECK_IN_INTERVAL = 15 * 60 * 1000L // 15 minutes
        
        /**
         * Schedule periodic check-ins
         */
        fun scheduleCheckIn(context: Context) {
            val alarmManager = context.getSystemService(Context.ALARM_SERVICE) as AlarmManager
            
            val intent = Intent(context, CheckInService::class.java)
            val pendingIntent = PendingIntent.getService(
                context,
                0,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )
            
            // Schedule repeating alarm
            alarmManager.setRepeating(
                AlarmManager.ELAPSED_REALTIME_WAKEUP,
                SystemClock.elapsedRealtime() + CHECK_IN_INTERVAL,
                CHECK_IN_INTERVAL,
                pendingIntent
            )
            
            Log.i(TAG, "Check-in scheduled every ${CHECK_IN_INTERVAL / 60000} minutes")
        }
    }
}
