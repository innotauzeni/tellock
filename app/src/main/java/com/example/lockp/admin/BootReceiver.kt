package com.example.lockp.admin

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.util.Log
import com.example.lockp.controller.LockController
import com.example.lockp.service.AutoLockService
import com.example.lockp.service.CheckInService

/**
 * Boot Receiver - Ensures lock state persists after reboot
 * Starts automatic payment checking service
 */
class BootReceiver : BroadcastReceiver() {
    
    override fun onReceive(context: Context, intent: Intent) {
        if (Intent.ACTION_BOOT_COMPLETED == intent.action) {
            Log.i(TAG, "Device booted - checking lock state")
            
            // Restore lock state if device was locked
            val lockController = LockController(context)
            if (lockController.isDeviceLocked()) {
                Log.i(TAG, "Device was locked - reapplying lock")
                lockController.applyLock()
            }
            
            // Start auto-lock service (checks payment dates automatically)
            AutoLockService.start(context)
            
            // Start check-in service
            CheckInService.scheduleCheckIn(context)
        }
    }
    
    companion object {
        private const val TAG = "BootReceiver"
    }
}

