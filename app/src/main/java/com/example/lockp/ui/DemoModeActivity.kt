package com.example.lockp.ui

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import android.widget.Toast
import com.example.lockp.R
import com.example.lockp.controller.LockController
import com.example.lockp.storage.PaymentScheduleManager
import com.example.lockp.storage.SecureStorage
import org.json.JSONArray
import org.json.JSONObject
import java.text.SimpleDateFormat
import java.util.*

/**
 * Demo Mode Activity - For showcasing app to potential clients
 * Allows easy navigation through all features without actual enrollment
 */
class DemoModeActivity : Activity() {
    
    private lateinit var storage: SecureStorage
    private lateinit var paymentSchedule: PaymentScheduleManager
    private lateinit var lockController: LockController
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_demo_mode)
        
        storage = SecureStorage(this)
        paymentSchedule = PaymentScheduleManager(this)
        lockController = LockController(this)
        
        setupDemoData()
        setupButtons()
    }
    
    /**
     * Setup demo data for showcase
     */
    private fun setupDemoData() {
        // Create demo device ID
        storage.setDeviceId("DEMO_DEVICE_001")
        
        // Create demo payment schedule
        val demoSchedule = createDemoPaymentSchedule()
        paymentSchedule.saveSchedule(demoSchedule)
        
        Toast.makeText(this, "Demo Mode Activated", Toast.LENGTH_SHORT).show()
    }
    
    /**
     * Setup navigation buttons
     */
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
        
        findViewById<Button>(R.id.btn_show_lock_screen).setOnClickListener {
            showLockScreen()
        }
        
        findViewById<Button>(R.id.btn_show_sync).setOnClickListener {
            showSync()
        }
        
        findViewById<Button>(R.id.btn_simulate_overdue).setOnClickListener {
            simulateOverduePayment()
        }
        
        findViewById<Button>(R.id.btn_simulate_reminder).setOnClickListener {
            simulatePaymentReminder()
        }
        
        findViewById<Button>(R.id.btn_reset_demo).setOnClickListener {
            resetDemo()
        }
        
        findViewById<Button>(R.id.btn_exit_demo).setOnClickListener {
            exitDemo()
        }
    }
    
    private fun showEnrollment() {
        val intent = Intent(this, EnrollmentActivity::class.java)
        startActivity(intent)
    }
    
    private fun showDashboard() {
        val intent = Intent(this, DashboardActivity::class.java)
        intent.putExtra("DEMO_MODE", true)
        startActivity(intent)
    }
    
    private fun showPaymentSchedule() {
        val intent = Intent(this, PaymentScheduleActivity::class.java)
        startActivity(intent)
    }
    
    private fun showLockScreen() {
        // Simulate lock
        storage.setLockState(true)
        storage.setLockReason("Demo: Payment #2 overdue\nDue: Jan 15, 2026\nAmount: $500.00")
        storage.setPaymentDueDate("Jan 15, 2026")
        
        val intent = Intent(this, LockScreenActivity::class.java)
        startActivity(intent)
    }
    
    private fun showSync() {
        val intent = Intent(this, SyncActivity::class.java)
        startActivity(intent)
    }
    
    private fun simulateOverduePayment() {
        // Create schedule with overdue payment
        val overdueSchedule = createDemoPaymentSchedule(overduePayment = true)
        paymentSchedule.saveSchedule(overdueSchedule)
        
        Toast.makeText(this, "Simulated overdue payment - Check will lock phone", Toast.LENGTH_LONG).show()
    }
    
    private fun simulatePaymentReminder() {
        // Create schedule with payment due in 5 days
        val reminderSchedule = createDemoPaymentSchedule(daysUntilDue = 5)
        paymentSchedule.saveSchedule(reminderSchedule)
        
        Toast.makeText(this, "Simulated payment reminder - Will show notification", Toast.LENGTH_LONG).show()
    }
    
    private fun resetDemo() {
        // Clear demo data
        storage.setLockState(false)
        storage.setLockReason(null)
        storage.setPaymentDueDate(null)
        
        // Reset payment schedule
        val normalSchedule = createDemoPaymentSchedule()
        paymentSchedule.saveSchedule(normalSchedule)
        
        Toast.makeText(this, "Demo reset - All data cleared", Toast.LENGTH_SHORT).show()
    }
    
    private fun exitDemo() {
        // Clear all demo data
        paymentSchedule.clearSchedule()
        storage.setLockState(false)
        
        Toast.makeText(this, "Exited demo mode", Toast.LENGTH_SHORT).show()
        finish()
    }
    
    /**
     * Create demo payment schedule
     */
    private fun createDemoPaymentSchedule(
        overduePayment: Boolean = false,
        daysUntilDue: Int = 30
    ): JSONObject {
        val dateFormat = SimpleDateFormat("yyyy-MM-dd", Locale.US)
        val calendar = Calendar.getInstance()
        
        val schedule = JSONObject()
        schedule.put("deviceId", "DEMO_DEVICE_001")
        schedule.put("customerId", "DEMO_CUSTOMER")
        schedule.put("customerName", "John Doe (Demo)")
        schedule.put("phoneModel", "Samsung Galaxy A14")
        schedule.put("phonePrice", 5000.00)
        schedule.put("downPayment", 500.00)
        schedule.put("totalAmount", 4500.00)
        schedule.put("installmentAmount", 500.00)
        schedule.put("numberOfPayments", 9)
        
        val payments = JSONArray()
        
        // Payment 1 - Paid
        calendar.add(Calendar.DAY_OF_YEAR, -30)
        payments.put(JSONObject().apply {
            put("paymentNumber", 1)
            put("dueDate", dateFormat.format(calendar.time))
            put("amount", 500.00)
            put("status", "paid")
            put("paidDate", dateFormat.format(calendar.time))
        })
        
        // Payment 2 - Current/Overdue/Upcoming
        calendar.add(Calendar.DAY_OF_YEAR, 30)
        if (overduePayment) {
            calendar.add(Calendar.DAY_OF_YEAR, -5) // 5 days overdue
        } else {
            calendar.add(Calendar.DAY_OF_YEAR, daysUntilDue)
        }
        payments.put(JSONObject().apply {
            put("paymentNumber", 2)
            put("dueDate", dateFormat.format(calendar.time))
            put("amount", 500.00)
            put("status", "pending")
        })
        
        // Remaining payments
        for (i in 3..9) {
            calendar.add(Calendar.DAY_OF_YEAR, 30)
            payments.put(JSONObject().apply {
                put("paymentNumber", i)
                put("dueDate", dateFormat.format(calendar.time))
                put("amount", 500.00)
                put("status", "pending")
            })
        }
        
        schedule.put("payments", payments)
        return schedule
    }
}
