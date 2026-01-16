package com.example.lockp.ui

import android.app.Activity
import android.os.Bundle
import android.widget.Button
import android.widget.EditText
import android.widget.TextView
import android.widget.Toast
import com.example.lockp.R
import com.example.lockp.controller.LockController
import com.example.lockp.storage.PaymentScheduleManager
import com.example.lockp.storage.SecureStorage
import java.security.MessageDigest

/**
 * Manual Unlock Activity - For shop staff to unlock phone manually
 * Used when customer pays at shop and has no internet
 */
class ManualUnlockActivity : Activity() {
    
    private lateinit var lockController: LockController
    private lateinit var paymentSchedule: PaymentScheduleManager
    private lateinit var storage: SecureStorage
    
    private lateinit var tvDeviceId: TextView
    private lateinit var tvPaymentInfo: TextView
    private lateinit var etUnlockCode: EditText
    private lateinit var etPaymentNumber: EditText
    private lateinit var btnUnlock: Button
    private lateinit var btnCancel: Button
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_manual_unlock)
        
        lockController = LockController(this)
        paymentSchedule = PaymentScheduleManager(this)
        storage = SecureStorage(this)
        
        initViews()
        setupListeners()
        loadDeviceInfo()
    }
    
    private fun initViews() {
        tvDeviceId = findViewById(R.id.tv_device_id)
        tvPaymentInfo = findViewById(R.id.tv_payment_info)
        etUnlockCode = findViewById(R.id.et_unlock_code)
        etPaymentNumber = findViewById(R.id.et_payment_number)
        btnUnlock = findViewById(R.id.btn_unlock)
        btnCancel = findViewById(R.id.btn_cancel)
    }
    
    private fun setupListeners() {
        btnUnlock.setOnClickListener {
            performManualUnlock()
        }
        
        btnCancel.setOnClickListener {
            finish()
        }
    }
    
    private fun loadDeviceInfo() {
        val deviceId = storage.getDeviceId() ?: "Unknown"
        tvDeviceId.text = "Device ID: $deviceId"
        
        // Show next payment info
        val nextPayment = paymentSchedule.getNextPaymentDue()
        if (nextPayment != null) {
            tvPaymentInfo.text = "Next Payment:\n" +
                    "Payment #${nextPayment.paymentNumber}\n" +
                    "Amount: $${String.format("%.2f", nextPayment.amount)}\n" +
                    "Status: ${if (nextPayment.isOverdue) "OVERDUE" else "Pending"}"
        } else {
            tvPaymentInfo.text = "No pending payments"
        }
    }
    
    /**
     * Perform manual unlock with code verification
     */
    private fun performManualUnlock() {
        val unlockCode = etUnlockCode.text.toString().trim()
        val paymentNumberStr = etPaymentNumber.text.toString().trim()
        
        if (unlockCode.isEmpty()) {
            Toast.makeText(this, "Please enter unlock code", Toast.LENGTH_SHORT).show()
            return
        }
        
        if (paymentNumberStr.isEmpty()) {
            Toast.makeText(this, "Please enter payment number", Toast.LENGTH_SHORT).show()
            return
        }
        
        val paymentNumber = paymentNumberStr.toIntOrNull()
        if (paymentNumber == null) {
            Toast.makeText(this, "Invalid payment number", Toast.LENGTH_SHORT).show()
            return
        }
        
        // Verify unlock code
        if (verifyUnlockCode(unlockCode, paymentNumber)) {
            // Mark payment as paid in local schedule
            paymentSchedule.markPaymentPaid(paymentNumber)
            
            // Unlock device
            lockController.unlockDevice()
            
            Toast.makeText(this, "Phone unlocked successfully!", Toast.LENGTH_LONG).show()
            
            // Close activity
            finish()
        } else {
            Toast.makeText(this, "Invalid unlock code", Toast.LENGTH_LONG).show()
        }
    }
    
    /**
     * Verify unlock code
     * Code format: MASTER_CODE or generated code based on device ID + payment number
     */
    private fun verifyUnlockCode(code: String, paymentNumber: Int): Boolean {
        // Master unlock code (for shop staff)
        if (code == MASTER_UNLOCK_CODE) {
            return true
        }
        
        // Generate device-specific code
        val deviceId = storage.getDeviceId() ?: return false
        val generatedCode = generateUnlockCode(deviceId, paymentNumber)
        
        return code.equals(generatedCode, ignoreCase = true)
    }
    
    /**
     * Generate unlock code based on device ID and payment number
     * Shop staff can generate this code using admin panel
     */
    private fun generateUnlockCode(deviceId: String, paymentNumber: Int): String {
        val input = "$deviceId-$paymentNumber-$SECRET_SALT"
        val md = MessageDigest.getInstance("SHA-256")
        val hash = md.digest(input.toByteArray())
        
        // Take first 6 characters of hex string
        return hash.joinToString("") { "%02x".format(it) }.take(6).uppercase()
    }
    
    companion object {
        private const val TAG = "ManualUnlockActivity"
        
        // Master unlock code (change this in production!)
        private const val MASTER_UNLOCK_CODE = "UNLOCK2026"
        
        // Secret salt for code generation (change this in production!)
        private const val SECRET_SALT = "LockP_Secret_2026"
        
        /**
         * Generate unlock code for admin panel
         * Call this from admin panel to generate code for customer
         */
        fun generateUnlockCodeForAdmin(deviceId: String, paymentNumber: Int): String {
            val input = "$deviceId-$paymentNumber-$SECRET_SALT"
            val md = MessageDigest.getInstance("SHA-256")
            val hash = md.digest(input.toByteArray())
            return hash.joinToString("") { "%02x".format(it) }.take(6).uppercase()
        }
    }
}
