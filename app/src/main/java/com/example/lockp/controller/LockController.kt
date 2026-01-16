package com.example.lockp.controller

import android.app.admin.DevicePolicyManager
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.util.Log
import com.example.lockp.admin.DeviceOwnerReceiver
import com.example.lockp.storage.SecureStorage
import com.example.lockp.ui.LockScreenActivity

/**
 * Lock Controller - Manages device lock/unlock operations
 * Uses Device Owner capabilities to enforce restrictions
 */
class LockController(context: Context) {
    
    private val context: Context = context.applicationContext
    private val dpm: DevicePolicyManager = DeviceOwnerReceiver.getDevicePolicyManager(context)
    private val adminComponent: ComponentName = DeviceOwnerReceiver.getComponentName(context)
    private val storage: SecureStorage = SecureStorage(context)
    
    // Demo mode flag
    private var isDemoMode: Boolean = false
    
    fun setDemoMode(enabled: Boolean) {
        isDemoMode = enabled
        Log.i(TAG, "Demo mode: $enabled")
    }
    
    fun isDemoMode(): Boolean = isDemoMode
    
    /**
     * Lock the device due to payment default
     */
    fun lockDevice(reason: String, paymentDueDate: String) {
        Log.i(TAG, "Locking device: $reason")
        
        // Save lock state
        storage.setLockState(true)
        storage.setLockReason(reason)
        storage.setPaymentDueDate(paymentDueDate)
        
        // Apply device restrictions
        applyLock()
        
        // Show lock screen
        showLockScreen()
    }
    
    /**
     * Unlock the device after payment received
     */
    fun unlockDevice() {
        Log.i(TAG, "Unlocking device")
        
        // Clear lock state
        storage.setLockState(false)
        storage.setLockReason(null)
        storage.setPaymentDueDate(null)
        
        // Remove restrictions
        removeLock()
    }
    
    /**
     * Apply device owner restrictions
     */
    fun applyLock() {
        if (isDemoMode) {
            Log.i(TAG, "Demo mode: Simulating lock (no actual restrictions applied)")
            showLockScreen()
            return
        }
        
        if (!isDeviceOwner()) {
            Log.e(TAG, "Not device owner - cannot apply lock")
            return
        }
        
        try {
            // Disable user apps (keep system apps and whitelisted apps)
            val policyController = PolicyController(context)
            policyController.disableUserApps()
            
            // Set lock task packages (kiosk mode)
            val lockTaskPackages = arrayOf(
                context.packageName, // This app
                "com.android.phone", // Phone app
                "com.android.mms" // SMS app
            )
            dpm.setLockTaskPackages(adminComponent, lockTaskPackages)
            
            // Start lock task mode
            showLockScreen()
            
        } catch (e: Exception) {
            Log.e(TAG, "Error applying lock", e)
        }
    }
    
    /**
     * Remove device restrictions
     */
    fun removeLock() {
        if (isDemoMode) {
            Log.i(TAG, "Demo mode: Simulating unlock (no actual restrictions to remove)")
            return
        }
        
        if (!isDeviceOwner()) {
            Log.e(TAG, "Not device owner - cannot remove lock")
            return
        }
        
        try {
            // Re-enable user apps
            val policyController = PolicyController(context)
            policyController.enableUserApps()
            
            // Clear lock task packages
            dpm.setLockTaskPackages(adminComponent, emptyArray())
            
        } catch (e: Exception) {
            Log.e(TAG, "Error removing lock", e)
        }
    }
    
    /**
     * Show lock screen activity
     */
    private fun showLockScreen() {
        val intent = Intent(context, LockScreenActivity::class.java).apply {
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TASK)
        }
        context.startActivity(intent)
    }
    
    /**
     * Check if device is currently locked
     */
    fun isDeviceLocked(): Boolean = storage.isLocked()
    
    /**
     * Check if app is device owner
     */
    fun isDeviceOwner(): Boolean = dpm.isDeviceOwnerApp(context.packageName)
    
    /**
     * Get lock reason
     */
    fun getLockReason(): String? = storage.getLockReason()
    
    /**
     * Get payment due date
     */
    fun getPaymentDueDate(): String? = storage.getPaymentDueDate()
    
    companion object {
        private const val TAG = "LockController"
    }
}
