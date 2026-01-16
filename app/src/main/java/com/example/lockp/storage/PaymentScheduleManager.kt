package com.example.lockp.storage

import android.content.Context
import android.util.Log
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.text.SimpleDateFormat
import java.util.*

/**
 * Payment Schedule Manager - Manages offline payment schedule
 * Downloads schedule once during enrollment, checks dates automatically
 */
class PaymentScheduleManager(context: Context) {
    
    private val context: Context = context.applicationContext
    private val scheduleFile: File = File(context.filesDir, ".payment_schedule")
    
    /**
     * Save payment schedule locally (called during enrollment)
     */
    fun saveSchedule(scheduleJson: String) {
        try {
            scheduleFile.writeText(scheduleJson)
            Log.i(TAG, "Payment schedule saved locally")
        } catch (e: Exception) {
            Log.e(TAG, "Error saving payment schedule", e)
        }
    }
    
    /**
     * Save payment schedule from JSON object
     */
    fun saveSchedule(schedule: JSONObject) {
        saveSchedule(schedule.toString())
    }
    
    /**
     * Get next payment due date
     * Returns null if no payment is due or schedule not found
     */
    fun getNextPaymentDue(): PaymentInfo? {
        try {
            if (!scheduleFile.exists()) {
                Log.w(TAG, "Payment schedule file not found")
                return null
            }
            
            val scheduleJson = JSONObject(scheduleFile.readText())
            val payments = scheduleJson.optJSONArray("payments") ?: return null
            
            val now = System.currentTimeMillis()
            val dateFormat = SimpleDateFormat("yyyy-MM-dd", Locale.US)
            
            // Find next unpaid payment
            for (i in 0 until payments.length()) {
                val payment = payments.getJSONObject(i)
                val status = payment.optString("status", "pending")
                
                if (status != "paid") {
                    val dueDateStr = payment.optString("dueDate")
                    val dueDate = dateFormat.parse(dueDateStr)
                    
                    if (dueDate != null) {
                        return PaymentInfo(
                            paymentNumber = payment.optInt("paymentNumber", i + 1),
                            dueDate = dueDate.time,
                            amount = payment.optDouble("amount", 0.0),
                            status = status,
                            isOverdue = dueDate.time < now
                        )
                    }
                }
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error getting next payment", e)
        }
        
        return null
    }
    
    /**
     * Check if payment is overdue RIGHT NOW
     * This is the key method for automatic locking
     */
    fun isPaymentOverdue(): Boolean {
        val nextPayment = getNextPaymentDue() ?: return false
        return nextPayment.isOverdue
    }
    
    /**
     * Get days until next payment (negative if overdue)
     */
    fun getDaysUntilNextPayment(): Int? {
        val nextPayment = getNextPaymentDue() ?: return null
        val now = System.currentTimeMillis()
        val diff = nextPayment.dueDate - now
        return (diff / (1000 * 60 * 60 * 24)).toInt()
    }
    
    /**
     * Mark payment as paid (when synced with server)
     */
    fun markPaymentPaid(paymentNumber: Int) {
        try {
            if (!scheduleFile.exists()) return
            
            val scheduleJson = JSONObject(scheduleFile.readText())
            val payments = scheduleJson.optJSONArray("payments") ?: return
            
            for (i in 0 until payments.length()) {
                val payment = payments.getJSONObject(i)
                if (payment.optInt("paymentNumber") == paymentNumber) {
                    payment.put("status", "paid")
                    payment.put("paidDate", SimpleDateFormat("yyyy-MM-dd", Locale.US).format(Date()))
                    break
                }
            }
            
            scheduleFile.writeText(scheduleJson.toString())
            Log.i(TAG, "Payment $paymentNumber marked as paid")
            
        } catch (e: Exception) {
            Log.e(TAG, "Error marking payment paid", e)
        }
    }
    
    /**
     * Get all payments
     */
    fun getAllPayments(): List<PaymentInfo> {
        val paymentList = mutableListOf<PaymentInfo>()
        
        try {
            if (!scheduleFile.exists()) return paymentList
            
            val scheduleJson = JSONObject(scheduleFile.readText())
            val payments = scheduleJson.optJSONArray("payments") ?: return paymentList
            
            val dateFormat = SimpleDateFormat("yyyy-MM-dd", Locale.US)
            val now = System.currentTimeMillis()
            
            for (i in 0 until payments.length()) {
                val payment = payments.getJSONObject(i)
                val dueDateStr = payment.optString("dueDate")
                val dueDate = dateFormat.parse(dueDateStr)
                
                if (dueDate != null) {
                    paymentList.add(
                        PaymentInfo(
                            paymentNumber = payment.optInt("paymentNumber", i + 1),
                            dueDate = dueDate.time,
                            amount = payment.optDouble("amount", 0.0),
                            status = payment.optString("status", "pending"),
                            isOverdue = dueDate.time < now && payment.optString("status") != "paid"
                        )
                    )
                }
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error getting all payments", e)
        }
        
        return paymentList
    }
    
    /**
     * Check if schedule exists
     */
    fun hasSchedule(): Boolean = scheduleFile.exists()
    
    /**
     * Get total amount remaining
     */
    fun getTotalRemaining(): Double {
        var total = 0.0
        getAllPayments().forEach { payment ->
            if (payment.status != "paid") {
                total += payment.amount
            }
        }
        return total
    }
    
    /**
     * Get payment schedule summary
     */
    fun getScheduleSummary(): ScheduleSummary {
        val payments = getAllPayments()
        val totalPayments = payments.size
        val paidPayments = payments.count { it.status == "paid" }
        val overduePayments = payments.count { it.isOverdue && it.status != "paid" }
        val nextPayment = getNextPaymentDue()
        
        return ScheduleSummary(
            totalPayments = totalPayments,
            paidPayments = paidPayments,
            overduePayments = overduePayments,
            nextPaymentDate = nextPayment?.dueDate,
            nextPaymentAmount = nextPayment?.amount ?: 0.0,
            totalRemaining = getTotalRemaining()
        )
    }
    
    /**
     * Clear schedule (for testing or reset)
     */
    fun clearSchedule() {
        if (scheduleFile.exists()) {
            scheduleFile.delete()
            Log.i(TAG, "Payment schedule cleared")
        }
    }
    
    companion object {
        private const val TAG = "PaymentScheduleManager"
    }
}

/**
 * Payment information data class
 */
data class PaymentInfo(
    val paymentNumber: Int,
    val dueDate: Long,
    val amount: Double,
    val status: String,
    val isOverdue: Boolean
)

/**
 * Schedule summary data class
 */
data class ScheduleSummary(
    val totalPayments: Int,
    val paidPayments: Int,
    val overduePayments: Int,
    val nextPaymentDate: Long?,
    val nextPaymentAmount: Double,
    val totalRemaining: Double
)
