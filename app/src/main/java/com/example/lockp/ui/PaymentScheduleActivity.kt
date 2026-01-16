package com.example.lockp.ui

import android.app.Activity
import android.os.Bundle
import android.util.Log
import android.view.View
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ProgressBar
import android.widget.TextView
import android.widget.Toast
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import com.example.lockp.R
import com.example.lockp.api.ApiClient
import com.example.lockp.storage.SecureStorage
import org.json.JSONObject

/**
 * Payment Schedule Activity - Shows customer's payment plan and schedule
 */
class PaymentScheduleActivity : Activity() {
    
    private lateinit var storage: SecureStorage
    private lateinit var apiClient: ApiClient
    
    private lateinit var progressBar: ProgressBar
    private lateinit var contentLayout: LinearLayout
    private lateinit var tvPhoneModel: TextView
    private lateinit var tvTotalAmount: TextView
    private lateinit var tvDeposit: TextView
    private lateinit var tvRemaining: TextView
    private lateinit var tvWeeklyAmount: TextView
    private lateinit var tvPaidWeeks: TextView
    private lateinit var tvRemainingWeeks: TextView
    private lateinit var tvProgressPercent: TextView
    private lateinit var progressBarPayment: ProgressBar
    private lateinit var tvNextPayment: TextView
    private lateinit var tvOverdueWarning: TextView
    private lateinit var recyclerView: RecyclerView
    private lateinit var btnRefresh: Button
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_payment_schedule)
        
        storage = SecureStorage(this)
        apiClient = ApiClient(this)
        
        initViews()
        setupListeners()
        loadPaymentSchedule()
    }
    
    private fun initViews() {
        progressBar = findViewById(R.id.progress_bar)
        contentLayout = findViewById(R.id.content_layout)
        tvPhoneModel = findViewById(R.id.tv_phone_model)
        tvTotalAmount = findViewById(R.id.tv_total_amount)
        tvDeposit = findViewById(R.id.tv_deposit)
        tvRemaining = findViewById(R.id.tv_remaining)
        tvWeeklyAmount = findViewById(R.id.tv_weekly_amount)
        tvPaidWeeks = findViewById(R.id.tv_paid_weeks)
        tvRemainingWeeks = findViewById(R.id.tv_remaining_weeks)
        tvProgressPercent = findViewById(R.id.tv_progress_percent)
        progressBarPayment = findViewById(R.id.progress_bar_payment)
        tvNextPayment = findViewById(R.id.tv_next_payment)
        tvOverdueWarning = findViewById(R.id.tv_overdue_warning)
        recyclerView = findViewById(R.id.recycler_schedule)
        btnRefresh = findViewById(R.id.btn_refresh)
        
        recyclerView.layoutManager = LinearLayoutManager(this)
    }
    
    private fun setupListeners() {
        btnRefresh.setOnClickListener {
            loadPaymentSchedule()
        }
    }
    
    private fun loadPaymentSchedule() {
        val deviceId = storage.getDeviceId()
        if (deviceId == null) {
            Toast.makeText(this, "Device not registered", Toast.LENGTH_SHORT).show()
            finish()
            return
        }
        
        progressBar.visibility = View.VISIBLE
        contentLayout.visibility = View.GONE
        
        Thread {
            try {
                val response = apiClient.getPaymentSchedule(deviceId)
                val json = JSONObject(response)
                
                runOnUiThread {
                    displaySchedule(json)
                    progressBar.visibility = View.GONE
                    contentLayout.visibility = View.VISIBLE
                }
                
            } catch (e: Exception) {
                Log.e(TAG, "Failed to load schedule", e)
                runOnUiThread {
                    Toast.makeText(this, "Failed to load schedule: ${e.message}", Toast.LENGTH_LONG).show()
                    progressBar.visibility = View.GONE
                }
            }
        }.start()
    }
    
    private fun displaySchedule(json: JSONObject) {
        val plan = json.getJSONObject("plan")
        val summary = json.getJSONObject("summary")
        val schedule = json.getJSONArray("schedule")
        
        // Plan details
        tvPhoneModel.text = plan.getString("phoneModel")
        tvTotalAmount.text = "$${plan.getDouble("totalAmount")}"
        tvDeposit.text = "$${plan.getDouble("depositAmount")}"
        tvRemaining.text = "$${summary.getDouble("remainingBalance")}"
        tvWeeklyAmount.text = "$${plan.getDouble("weeklyAmount")}/week"
        
        // Progress
        val paidWeeks = summary.getInt("paidWeeks")
        val remainingWeeks = summary.getInt("remainingWeeks")
        val progressPercent = summary.getInt("progressPercentage")
        
        tvPaidWeeks.text = "$paidWeeks weeks paid"
        tvRemainingWeeks.text = "$remainingWeeks weeks remaining"
        tvProgressPercent.text = "$progressPercent%"
        progressBarPayment.progress = progressPercent
        
        // Next payment
        if (json.has("nextPayment") && !json.isNull("nextPayment")) {
            val nextPayment = json.getJSONObject("nextPayment")
            val weekNumber = nextPayment.getInt("weekNumber")
            val amount = nextPayment.getDouble("amount")
            val daysUntilDue = nextPayment.getInt("daysUntilDue")
            
            tvNextPayment.text = "Week $weekNumber: $$amount due in $daysUntilDue days"
            tvNextPayment.visibility = View.VISIBLE
        } else {
            tvNextPayment.visibility = View.GONE
        }
        
        // Overdue warning
        if (summary.getBoolean("isOverdue")) {
            val overdueAmount = summary.getDouble("overdueAmount")
            tvOverdueWarning.text = "⚠️ OVERDUE: $$overdueAmount"
            tvOverdueWarning.visibility = View.VISIBLE
        } else {
            tvOverdueWarning.visibility = View.GONE
        }
        
        // Schedule list
        val scheduleList = mutableListOf<PaymentItem>()
        for (i in 0 until schedule.length()) {
            val payment = schedule.getJSONObject(i)
            scheduleList.add(
                PaymentItem(
                    weekNumber = payment.getInt("weekNumber"),
                    amount = payment.getDouble("amount"),
                    dueDate = payment.getString("dueDate"),
                    status = payment.getString("status"),
                    isPaid = payment.getBoolean("isPaid"),
                    isOverdue = payment.getBoolean("isOverdue"),
                    transactionRef = payment.optString("transactionReference", "")
                )
            )
        }
        
        recyclerView.adapter = PaymentScheduleAdapter(scheduleList)
    }
    
    companion object {
        private const val TAG = "PaymentScheduleActivity"
    }
}

data class PaymentItem(
    val weekNumber: Int,
    val amount: Double,
    val dueDate: String,
    val status: String,
    val isPaid: Boolean,
    val isOverdue: Boolean,
    val transactionRef: String
)
