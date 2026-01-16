package com.example.lockp.controller

import android.app.admin.DevicePolicyManager
import android.content.ComponentName
import android.content.Context
import android.content.pm.ApplicationInfo
import android.content.pm.PackageManager
import android.os.UserManager
import android.util.Log
import com.example.lockp.admin.DeviceOwnerReceiver

/**
 * Policy Controller - Manages device policies and app restrictions
 */
class PolicyController(context: Context) {
    
    private val context: Context = context.applicationContext
    private val dpm: DevicePolicyManager = DeviceOwnerReceiver.getDevicePolicyManager(context)
    private val adminComponent: ComponentName = DeviceOwnerReceiver.getComponentName(context)
    private val pm: PackageManager = context.packageManager
    
    /**
     * Disable all user apps except whitelisted ones
     */
    fun disableUserApps() {
        if (!isDeviceOwner()) {
            Log.e(TAG, "Not device owner")
            return
        }
        
        val apps = pm.getInstalledApplications(PackageManager.GET_META_DATA)
        
        for (app in apps) {
            val packageName = app.packageName
            
            // Skip system apps, this app, and whitelisted apps
            if (isSystemApp(app) || 
                packageName == context.packageName ||
                WHITELISTED_PACKAGES.contains(packageName)) {
                continue
            }
            
            try {
                // Hide app from launcher
                dpm.setApplicationHidden(adminComponent, packageName, true)
                Log.d(TAG, "Disabled app: $packageName")
            } catch (e: Exception) {
                Log.w(TAG, "Could not disable app: $packageName", e)
            }
        }
    }
    
    /**
     * Re-enable all user apps
     */
    fun enableUserApps() {
        if (!isDeviceOwner()) {
            Log.e(TAG, "Not device owner")
            return
        }
        
        val apps = pm.getInstalledApplications(PackageManager.GET_META_DATA)
        
        for (app in apps) {
            val packageName = app.packageName
            
            try {
                // Unhide app
                if (dpm.isApplicationHidden(adminComponent, packageName)) {
                    dpm.setApplicationHidden(adminComponent, packageName, false)
                    Log.d(TAG, "Enabled app: $packageName")
                }
            } catch (e: Exception) {
                Log.w(TAG, "Could not enable app: $packageName", e)
            }
        }
    }
    
    /**
     * Set user restrictions
     */
    fun setUserRestrictions(locked: Boolean) {
        if (!isDeviceOwner()) {
            return
        }
        
        if (locked) {
            // Prevent factory reset
            dpm.addUserRestriction(adminComponent, UserManager.DISALLOW_FACTORY_RESET)
            
            // Prevent app installation/uninstallation
            dpm.addUserRestriction(adminComponent, UserManager.DISALLOW_INSTALL_APPS)
            dpm.addUserRestriction(adminComponent, UserManager.DISALLOW_UNINSTALL_APPS)
            
            // Prevent safe mode
            dpm.addUserRestriction(adminComponent, UserManager.DISALLOW_SAFE_BOOT)
            
        } else {
            // Remove restrictions
            dpm.clearUserRestriction(adminComponent, UserManager.DISALLOW_FACTORY_RESET)
            dpm.clearUserRestriction(adminComponent, UserManager.DISALLOW_INSTALL_APPS)
            dpm.clearUserRestriction(adminComponent, UserManager.DISALLOW_UNINSTALL_APPS)
            dpm.clearUserRestriction(adminComponent, UserManager.DISALLOW_SAFE_BOOT)
        }
    }
    
    /**
     * Check if app is a system app
     */
    private fun isSystemApp(app: ApplicationInfo): Boolean {
        return (app.flags and ApplicationInfo.FLAG_SYSTEM) != 0
    }
    
    /**
     * Check if device owner
     */
    private fun isDeviceOwner(): Boolean {
        return dpm.isDeviceOwnerApp(context.packageName)
    }
    
    companion object {
        private const val TAG = "PolicyController"
        
        // Apps that should remain enabled during lock
        private val WHITELISTED_PACKAGES = listOf(
            "com.android.phone",
            "com.android.mms",
            "com.android.contacts",
            "com.android.dialer",
            "com.android.settings" // Limited access
        )
    }
}
