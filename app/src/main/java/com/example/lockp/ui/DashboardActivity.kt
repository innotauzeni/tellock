package com.example.lockp.ui

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import com.example.lockp.R
import com.example.lockp.controller.LockController
import com.example.lockp.service.CheckInService
import com.example.lockp.storage.SecureStorage

/**
 * Dashboard Activity - Main screen when device is enrolled and unlocked
 * Shows device status and provides manual check-in option
 */
class DashboardActivity : Activity() {
    
    private lateinit var lockController: LockController
    private lateinit var storage: SecureStorage
    private lateinit var tvDeviceStatus: TextView
    private lateinit var tvDeviceId: TextView
    private lateinit var tvLastCheckIn: TextView
    private lateinit var btnCheckIn: Button
    private lateinit var btnViewSchedule: Button
    private lateinit var btnSync: Button
    private lateinit var btnRefresh: Button
    private var isDemoMode = false
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_dashboard)
        
        lockController = LockController(this)
        storage = SecureStorage(this)
        
        // Check if demo mode is enabled
        isDemoMode = intent.getBooleanExtra("DEMO_MODE", false)
        if (isDemoMode) {
            lockController.setDemoMode(true)
        }
        
        initViews()
        setupListeners()
        updateUI()
    }
    
    private fun initViews() {
        tvDeviceStatus = findViewById(R.id.tv_device_status)
        tvDeviceId = findViewById(R.id.tv_device_id)
        tvLastCheckIn = findViewById(R.id.tv_last_checkin)
        btnCheckIn = findViewById(R.id.btn_checkin)
        btnViewSchedule = findViewById(R.id.btn_view_schedule)
        btnSync = findViewById(R.id.btn_sync)
        btnRefresh = findViewById(R.id.btn_refresh)
    }
    
    private fun setupListeners() {
        btnCheckIn.setOnClickListener {
            performManualCheckIn()
        }
        
        btnViewSchedule.setOnClickListener {
            val intent = Intent(this, PaymentScheduleActivity::class.java)
            startActivity(intent)
        }
        
        btnSync.setOnClickListener {
            val intent = Intent(this, SyncActivity::class.java)
            startActivity(intent)
        }
        
        btnRefresh.setOnClickListener {
            updateUI()
        }
    }
    
    private fun updateUI() {
        // Device ID
        val deviceId = storage.getDeviceId()
        val demoPrefix = if (isDemoMode) "⚠️ DEMO MODE ⚠️\n" else ""
        tvDeviceId.text = "${demoPrefix}Device ID: ${deviceId ?: "Not registered"}"
        
        // Device Status
        val status = when {
            isDemoMode && !lockController.isDeviceOwner() -> "⚠️ Demo Mode (No Device Owner)"
            !lockController.isDeviceOwner() -> "⚠️ Not Device Owner"
            lockController.isDeviceLocked() -> "🔒 Locked"
            else -> "✅ Active"
        }
        tvDeviceStatus.text = "Status: $status"
        
        // Last Check-in
        val lastCheckIn = storage.getLastCheckIn()
        val checkInText = if (lastCheckIn > 0) {
            val minutesAgo = (System.currentTimeMillis() - lastCheckIn) / 60000
            "$minutesAgo minutes ago"
        } else {
            "Never"
        }
        tvLastCheckIn.text = "Last Check-in: $checkInText"
    }
    
    private fun performManualCheckIn() {
        btnCheckIn.isEnabled = false
        btnCheckIn.text = "Checking in..."
        
        // Start check-in service
        val intent = Intent(this, CheckInService::class.java)
        startService(intent)
        
        // Re-enable button after 3 seconds
        btnCheckIn.postDelayed({
            btnCheckIn.isEnabled = true
            btnCheckIn.text = "Check In Now"
            updateUI()
        }, 3000)
    }
    
    override fun onResume() {
        super.onResume()
        
        // Check if device got locked
        if (lockController.isDeviceLocked()) {
            val intent = Intent(this, LockScreenActivity::class.java)
            startActivity(intent)
            finish()
        } else {
            updateUI()
        }
    }
}
