package com.example.lockp.ui

import android.graphics.Color
import android.view.LayoutInflater
import android.view.View
import android.view.ViewGroup
import android.widget.TextView
import androidx.recyclerview.widget.RecyclerView
import com.example.lockp.R
import java.text.SimpleDateFormat
import java.util.*

class PaymentScheduleAdapter(private val payments: List<PaymentItem>) :
    RecyclerView.Adapter<PaymentScheduleAdapter.ViewHolder>() {
    
    class ViewHolder(view: View) : RecyclerView.ViewHolder(view) {
        val tvWeek: TextView = view.findViewById(R.id.tv_week)
        val tvAmount: TextView = view.findViewById(R.id.tv_amount)
        val tvDueDate: TextView = view.findViewById(R.id.tv_due_date)
        val tvStatus: TextView = view.findViewById(R.id.tv_status)
        val container: View = view.findViewById(R.id.payment_item_container)
    }
    
    override fun onCreateViewHolder(parent: ViewGroup, viewType: Int): ViewHolder {
        val view = LayoutInflater.from(parent.context)
            .inflate(R.layout.item_payment_schedule, parent, false)
        return ViewHolder(view)
    }
    
    override fun onBindViewHolder(holder: ViewHolder, position: Int) {
        val payment = payments[position]
        
        holder.tvWeek.text = "Week ${payment.weekNumber}"
        holder.tvAmount.text = "$${payment.amount}"
        
        // Format due date
        try {
            val inputFormat = SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss", Locale.getDefault())
            val outputFormat = SimpleDateFormat("MMM dd, yyyy", Locale.getDefault())
            val date = inputFormat.parse(payment.dueDate)
            holder.tvDueDate.text = "Due: ${outputFormat.format(date)}"
        } catch (e: Exception) {
            holder.tvDueDate.text = "Due: ${payment.dueDate.substring(0, 10)}"
        }
        
        // Status styling
        when {
            payment.isPaid -> {
                holder.tvStatus.text = "✓ PAID"
                holder.tvStatus.setTextColor(Color.parseColor("#4CAF50"))
                holder.container.setBackgroundColor(Color.parseColor("#E8F5E9"))
            }
            payment.isOverdue -> {
                holder.tvStatus.text = "⚠ OVERDUE"
                holder.tvStatus.setTextColor(Color.parseColor("#F44336"))
                holder.container.setBackgroundColor(Color.parseColor("#FFEBEE"))
            }
            else -> {
                holder.tvStatus.text = "○ PENDING"
                holder.tvStatus.setTextColor(Color.parseColor("#FF9800"))
                holder.container.setBackgroundColor(Color.parseColor("#FFF3E0"))
            }
        }
    }
    
    override fun getItemCount() = payments.size
}
