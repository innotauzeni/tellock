package com.example.lockp

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import com.example.lockp.controller.LockController
import com.example.lockp.storage.SecureStorage
import com.example.lockp.ui.EnrollmentActivity
import com.example.lockp.ui.LockScreenActivity

/**
 * Main Activity - Splash screen and router
 * Determines which screen to show based on device state
 */
class MainActivity : Activity() {
    
    private lateinit var lockController: LockController
    private lateinit var storage: SecureStorage
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_splash)
        
        lockController = LockController(this)
        storage = SecureStorage(this)
        
        // Show splash for 2 seconds then route to appropriate screen
        Handler(Looper.getMainLooper()).postDelayed({
            routeToAppropriateScreen()
        }, SPLASH_DURATION)
    }
    
    /**
     * Route to the appropriate screen based on device state
     */
    private fun routeToAppropriateScreen() {
        val intent = when {
            // If device is locked, show lock screen
            lockController.isDeviceLocked() -> {
                Intent(this, LockScreenActivity::class.java)
            }
            // If device is not registered or not device owner, show enrollment
            !storage.isDeviceRegistered() || !lockController.isDeviceOwner() -> {
                Intent(this, EnrollmentActivity::class.java)
            }
            // If device is registered and unlocked, show dashboard
            else -> {
                Intent(this, com.example.lockp.ui.DashboardActivity::class.java)
            }
        }
        
        startActivity(intent)
        finish()
    }
    
    companion object {
        private const val SPLASH_DURATION = 2000L // 2 seconds
    }
}