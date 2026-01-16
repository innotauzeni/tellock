package com.example.lockp.ui

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import android.widget.Toast
import com.example.lockp.R
import com.example.lockp.sync.SyncManager
import java.text.SimpleDateFormat
import java.util.*

/**
 * Sync Activity - Manage offline data and synchronization
 */
class SyncActivity : Activity() {
    
    private lateinit var syncManager: SyncManager
    private lateinit var tvSyncStatus: TextView
    private lateinit var tvOnlineStatus: TextView
    private lateinit var tvLastSync: TextView
    private lateinit var tvPendingData: TextView
    private lateinit var btnSync: Button
    private lateinit var btnExport: Button
    private lateinit var btnRefresh: Button
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_sync)
        
        syncManager = SyncManager(this)
        
        initViews()
        setupListeners()
        updateUI()
    }
    
    private fun initViews() {
        tvSyncStatus = findViewById(R.id.tv_sync_status)
        tvOnlineStatus = findViewById(R.id.tv_online_status)
        tvLastSync = findViewById(R.id.tv_last_sync)
        tvPendingData = findViewById(R.id.tv_pending_data)
        btnSync = findViewById(R.id.btn_sync)
        btnExport = findViewById(R.id.btn_export)
        btnRefresh = findViewById(R.id.btn_refresh)
    }
    
    private fun setupListeners() {
        btnSync.setOnClickListener {
            performSync()
        }
        
        btnExport.setOnClickListener {
            exportData()
        }
        
        btnRefresh.setOnClickListener {
            updateUI()
        }
    }
    
    private fun updateUI() {
        val status = syncManager.getSyncStatus()
        
        // Online status
        tvOnlineStatus.text = if (status.isOnline) {
            "📶 Online"
        } else {
            "📵 Offline"
        }
        
        // Last sync time
        val lastSyncText = if (status.lastSyncTime > 0) {
            val date = Date(status.lastSyncTime)
            val format = SimpleDateFormat("MMM dd, yyyy HH:mm", Locale.US)
            format.format(date)
        } else {
            "Never"
        }
        tvLastSync.text = "Last Sync: $lastSyncText"
        
        // Pending data
        val pendingText = buildString {
            append("Pending Data:\n")
            append("• Check-ins: ${status.pendingCheckIns}\n")
            append("• Commands: ${status.pendingCommands}")
        }
        tvPendingData.text = pendingText
        
        // Sync button state
        btnSync.isEnabled = status.isOnline
        btnSync.text = if (status.isOnline) "Sync Now" else "Sync (Offline)"
        
        // Status message
        tvSyncStatus.text = when {
            !status.isOnline -> "⚠️ Working Offline\nData will sync when online"
            status.pendingCheckIns > 0 || status.pendingCommands > 0 -> 
                "⚠️ Pending data to sync"
            else -> "✅ All data synced"
        }
    }
    
    private fun performSync() {
        if (!syncManager.isOnline()) {
            Toast.makeText(this, "No internet connection", Toast.LENGTH_SHORT).show()
            return
        }
        
        btnSync.isEnabled = false
        btnSync.text = "Syncing..."
        tvSyncStatus.text = "Syncing data..."
        
        Thread {
            val result = syncManager.syncAll()
            
            runOnUiThread {
                if (result.success) {
                    val message = "Synced: ${result.checkInsSynced} check-ins, " +
                                "${result.commandsSynced} commands"
                    Toast.makeText(this, message, Toast.LENGTH_LONG).show()
                    tvSyncStatus.text = "✅ Sync completed successfully"
                } else {
                    Toast.makeText(this, "Sync failed: ${result.message}", Toast.LENGTH_LONG).show()
                    tvSyncStatus.text = "❌ Sync failed: ${result.message}"
                }
                
                btnSync.isEnabled = true
                btnSync.text = "Sync Now"
                updateUI()
            }
        }.start()
    }
    
    private fun exportData() {
        btnExport.isEnabled = false
        btnExport.text = "Exporting..."
        
        Thread {
            val file = syncManager.exportData()
            
            runOnUiThread {
                if (file != null) {
                    Toast.makeText(
                        this,
                        "Data exported to:\n${file.absolutePath}",
                        Toast.LENGTH_LONG
                    ).show()
                    
                    // Share file
                    val intent = Intent(Intent.ACTION_SEND).apply {
                        type = "text/plain"
                        putExtra(Intent.EXTRA_STREAM, android.net.Uri.fromFile(file))
                        putExtra(Intent.EXTRA_SUBJECT, "LockP Data Export")
                    }
                    startActivity(Intent.createChooser(intent, "Share export file"))
                } else {
                    Toast.makeText(this, "Export failed", Toast.LENGTH_SHORT).show()
                }
                
                btnExport.isEnabled = true
                btnExport.text = "Export Data"
            }
        }.start()
    }
    
    override fun onResume() {
        super.onResume()
        updateUI()
    }
}
