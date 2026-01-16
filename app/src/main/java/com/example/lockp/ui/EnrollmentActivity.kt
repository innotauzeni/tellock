package com.example.lockp.ui

import android.Manifest
import android.app.Activity
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.telephony.TelephonyManager
import android.util.Log
import android.widget.Button
import android.widget.TextView
import android.widget.Toast
import androidx.core.app.ActivityCompat
import com.example.lockp.R
import com.example.lockp.api.ApiClient
import com.example.lockp.api.models.DeviceInfo
import com.example.lockp.controller.LockController
import com.example.lockp.service.AutoLockService
import com.example.lockp.service.CheckInService
import com.example.lockp.storage.PaymentScheduleManager

/**
 * Enrollment Activity - Initial device registration
 */
class EnrollmentActivity : Activity() {
    
    private lateinit var tvStatus: TextView
    private lateinit var btnEnroll: Button
    private lateinit var btnDemoMode: Button
    private lateinit var lockController: LockController
    private var tapCount = 0
    private var isDemoMode = false
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_enrollment)
        
        lockController = LockController(this)
        
        tvStatus = findViewById(R.id.tv_status)
        btnEnroll = findViewById(R.id.btn_enroll)
        btnDemoMode = findViewById(R.id.btn_demo_mode)
        
        btnEnroll.setOnClickListener { enrollDevice() }
        btnDemoMode.setOnClickListener { enableDemoMode() }
        
        // Enable demo mode button by tapping status text 7 times
        tvStatus.setOnClickListener {
            tapCount++
            if (tapCount >= 7) {
                btnDemoMode.visibility = android.view.View.VISIBLE
                Toast.makeText(this, "Developer mode unlocked!", Toast.LENGTH_SHORT).show()
            }
        }
        
        checkDeviceOwnerStatus()
    }
    
    /**
     * Check if app is device owner
     */
    private fun checkDeviceOwnerStatus() {
        if (lockController.isDeviceOwner()) {
            tvStatus.text = "Device Owner: Active\nReady to enroll"
            btnEnroll.isEnabled = true
        } else {
            tvStatus.text = "Device Owner: Not Active\n\n" +
                           "Please provision this app as Device Owner using:\n" +
                           "adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver\n\n" +
                           "Tap here 7 times for demo mode"
            btnEnroll.isEnabled = false
        }
    }
    
    /**
     * Enable demo mode for testing without Device Owner
     */
    private fun enableDemoMode() {
        isDemoMode = true
        tvStatus.text = "⚠️ DEMO MODE ENABLED ⚠️\n\n" +
                       "Testing without Device Owner privileges.\n" +
                       "Lock features will be simulated.\n\n" +
                       "Ready to enroll in demo mode"
        btnEnroll.isEnabled = true
        btnDemoMode.visibility = android.view.View.GONE
        Toast.makeText(this, "Demo mode: Lock features will be simulated", Toast.LENGTH_LONG).show()
    }
    
    /**
     * Enroll device with backend
     */
    private fun enrollDevice() {
        if (!lockController.isDeviceOwner() && !isDemoMode) {
            Toast.makeText(this, "Not device owner", Toast.LENGTH_SHORT).show()
            return
        }
        
        // Check permissions
        if (!hasRequiredPermissions()) {
            requestPermissions()
            return
        }
        
        tvStatus.text = if (isDemoMode) {
            "⚠️ DEMO MODE ⚠️\nEnrolling device..."
        } else {
            "Enrolling device..."
        }
        btnEnroll.isEnabled = false
        
        Thread {
            try {
                // Gather device info
                val deviceInfo = gatherDeviceInfo()
                
                // Register with backend
                val apiClient = ApiClient(this)
                val deviceId = apiClient.registerDevice(deviceInfo)
                
                // CRITICAL: Download payment schedule and save locally
                // This allows offline payment enforcement
                try {
                    val scheduleJson = apiClient.getPaymentSchedule(deviceId)
                    val paymentSchedule = PaymentScheduleManager(this)
                    paymentSchedule.saveSchedule(scheduleJson)
                    Log.i(TAG, "Payment schedule downloaded and saved for offline use")
                } catch (e: Exception) {
                    Log.e(TAG, "Could not download payment schedule", e)
                    // Continue anyway - can sync later
                }
                
                runOnUiThread {
                    val prefix = if (isDemoMode) "⚠️ DEMO MODE ⚠️\n" else ""
                    tvStatus.text = "${prefix}Enrollment successful!\nDevice ID: $deviceId\n\n" +
                                   "Payment schedule downloaded.\n" +
                                   "Automatic payment checking enabled."
                    Toast.makeText(this, "Device enrolled - Auto-lock enabled", Toast.LENGTH_LONG).show()
                    
                    // Start check-in service
                    CheckInService.scheduleCheckIn(this)
                    
                    // Start auto-lock service (checks payment dates automatically)
                    AutoLockService.start(this)
                    
                    // Navigate to dashboard
                    val intent = Intent(this, DashboardActivity::class.java)
                    intent.putExtra("DEMO_MODE", isDemoMode)
                    startActivity(intent)
                    finish()
                }
                
            } catch (e: Exception) {
                Log.e(TAG, "Enrollment failed", e)
                runOnUiThread {
                    val prefix = if (isDemoMode) "⚠️ DEMO MODE ⚠️\n" else ""
                    tvStatus.text = "${prefix}Enrollment failed: ${e.message}"
                    btnEnroll.isEnabled = true
                }
            }
        }.start()
    }
    
    /**
     * Gather device information
     */
    private fun gatherDeviceInfo(): DeviceInfo {
        val info = DeviceInfo()
        
        // Android ID
        val androidId = Settings.Secure.getString(
            contentResolver,
            Settings.Secure.ANDROID_ID
        )
        info.androidId = androidId
        
        // IMEI (requires permission)
        try {
            val tm = getSystemService(TELEPHONY_SERVICE) as TelephonyManager
            if (ActivityCompat.checkSelfPermission(this, Manifest.permission.READ_PHONE_STATE) 
                == PackageManager.PERMISSION_GRANTED) {
                if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                    info.imei = tm.imei
                }
            }
        } catch (e: Exception) {
            Log.w(TAG, "Could not get IMEI", e)
        }
        
        // Device details
        info.model = Build.MODEL
        info.manufacturer = Build.MANUFACTURER
        info.osVersion = Build.VERSION.RELEASE
        info.appVersion = "1.0.0"
        
        return info
    }
    
    /**
     * Check if required permissions are granted
     */
    private fun hasRequiredPermissions(): Boolean {
        return ActivityCompat.checkSelfPermission(this, Manifest.permission.READ_PHONE_STATE) ==
                PackageManager.PERMISSION_GRANTED
    }
    
    /**
     * Request required permissions
     */
    private fun requestPermissions() {
        ActivityCompat.requestPermissions(
            this,
            arrayOf(Manifest.permission.READ_PHONE_STATE),
            PERMISSION_REQUEST
        )
    }
    
    override fun onRequestPermissionsResult(
        requestCode: Int,
        permissions: Array<out String>,
        grantResults: IntArray
    ) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults)
        
        if (requestCode == PERMISSION_REQUEST) {
            if (grantResults.isNotEmpty() && grantResults[0] == PackageManager.PERMISSION_GRANTED) {
                enrollDevice()
            } else {
                Toast.makeText(this, "Permission required for enrollment", Toast.LENGTH_SHORT).show()
            }
        }
    }
    
    companion object {
        private const val TAG = "EnrollmentActivity"
        private const val PERMISSION_REQUEST = 100
    }
}
