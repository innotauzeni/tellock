package com.example.lockp.ui

import android.app.Activity
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.view.WindowManager
import android.widget.Button
import android.widget.TextView
import com.example.lockp.R
import com.example.lockp.controller.LockController

/**
 * Lock Screen Activity - Displayed when device is locked
 * Runs in lock task mode (kiosk)
 */
class LockScreenActivity : Activity() {
    
    private lateinit var lockController: LockController
    private lateinit var tvMessage: TextView
    private lateinit var tvAmountDue: TextView
    private lateinit var tvDueDate: TextView
    private lateinit var btnPayNow: Button
    private lateinit var btnCallSupport: Button
    private lateinit var btnEmergency: Button
    private lateinit var btnManualUnlock: Button
    private var unlockTapCount = 0
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_lock_screen)
        
        // Keep screen on
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        
        // Prevent screenshots
        window.setFlags(
            WindowManager.LayoutParams.FLAG_SECURE,
            WindowManager.LayoutParams.FLAG_SECURE
        )
        
        lockController = LockController(this)
        
        initViews()
        setupListeners()
        updateUI()
        
        // Start lock task mode
        startLockTask()
    }
    
    private fun initViews() {
        tvMessage = findViewById(R.id.tv_message)
        tvAmountDue = findViewById(R.id.tv_amount_due)
        tvDueDate = findViewById(R.id.tv_due_date)
        btnPayNow = findViewById(R.id.btn_pay_now)
        btnCallSupport = findViewById(R.id.btn_call_support)
        btnEmergency = findViewById(R.id.btn_emergency)
        btnManualUnlock = findViewById(R.id.btn_manual_unlock)
    }
    
    private fun setupListeners() {
        btnPayNow.setOnClickListener { openPaymentMethod() }
        btnCallSupport.setOnClickListener { callSupport() }
        btnEmergency.setOnClickListener { dialEmergency() }
        
        // Hidden manual unlock button (tap 5 times to reveal)
        btnManualUnlock.visibility = android.view.View.GONE
        tvMessage.setOnClickListener {
            unlockTapCount++
            if (unlockTapCount >= 5) {
                btnManualUnlock.visibility = android.view.View.VISIBLE
                android.widget.Toast.makeText(this, "Manual unlock enabled", android.widget.Toast.LENGTH_SHORT).show()
            }
        }
        
        btnManualUnlock.setOnClickListener {
            val intent = Intent(this, ManualUnlockActivity::class.java)
            startActivity(intent)
        }
    }
    
    private fun updateUI() {
        val reason = lockController.getLockReason()
        val dueDate = lockController.getPaymentDueDate()
        
        tvMessage.text = reason ?: "Payment Required"
        tvDueDate.text = "Due: ${dueDate ?: "Contact Support"}"
        
        // Try to extract amount from reason (format: "Payment overdue - $44.44")
        val amountPattern = Regex("\\$([0-9]+\\.?[0-9]*)")
        val matchResult = amountPattern.find(reason ?: "")
        if (matchResult != null) {
            tvAmountDue.text = "Amount Due: $${matchResult.groupValues[1]}"
        } else {
            tvAmountDue.text = "Amount Due: Contact Support"
        }
    }
    
    /**
     * Open payment method (USSD or payment app)
     */
    private fun openPaymentMethod() {
        // Example: Open USSD code for mobile money
        val ussdCode = "*123#" // Configure based on payment provider
        
        val intent = Intent(Intent.ACTION_CALL).apply {
            data = Uri.parse("tel:${Uri.encode(ussdCode)}")
        }
        
        try {
            startActivity(intent)
        } catch (e: Exception) {
            // Fallback: show payment instructions
            showPaymentInstructions()
        }
    }
    
    /**
     * Call support number
     */
    private fun callSupport() {
        val supportNumber = "+1234567890" // Configure this
        
        val intent = Intent(Intent.ACTION_DIAL).apply {
            data = Uri.parse("tel:$supportNumber")
        }
        startActivity(intent)
    }
    
    /**
     * Dial emergency number
     */
    private fun dialEmergency() {
        val intent = Intent(Intent.ACTION_DIAL).apply {
            data = Uri.parse("tel:911") // Or local emergency number
        }
        startActivity(intent)
    }
    
    /**
     * Show payment instructions
     */
    private fun showPaymentInstructions() {
        android.app.AlertDialog.Builder(this)
            .setTitle("Payment Instructions")
            .setMessage("Please contact support to make payment:\n\n" +
                       "Phone: +1234567890\n" +
                       "Email: support@example.com")
            .setPositiveButton("OK", null)
            .show()
    }
    
    override fun onBackPressed() {
        // Prevent back button
    }
    
    override fun onResume() {
        super.onResume()
        
        // Check if device is still locked
        if (!lockController.isDeviceLocked()) {
            // Device unlocked - exit lock screen
            stopLockTask()
            finish()
        }
    }
}
