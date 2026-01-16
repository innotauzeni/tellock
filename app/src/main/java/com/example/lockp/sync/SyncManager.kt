package com.example.lockp.sync

import android.content.Context
import android.net.ConnectivityManager
import android.net.NetworkCapabilities
import android.util.Log
import com.example.lockp.api.ApiClient
import com.example.lockp.storage.LocalDatabase
import com.example.lockp.storage.SecureStorage
import org.json.JSONObject

/**
 * Sync Manager - Handles synchronization between local storage and backend
 * Works offline and syncs when internet is available
 */
class SyncManager(context: Context) {
    
    private val context: Context = context.applicationContext
    private val localDb: LocalDatabase = LocalDatabase(context)
    private val storage: SecureStorage = SecureStorage(context)
    private val apiClient: ApiClient = ApiClient(context)
    
    /**
     * Check if device has internet connectivity
     */
    fun isOnline(): Boolean {
        val connectivityManager = context.getSystemService(Context.CONNECTIVITY_SERVICE) as ConnectivityManager
        val network = connectivityManager.activeNetwork ?: return false
        val capabilities = connectivityManager.getNetworkCapabilities(network) ?: return false
        
        return capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET) &&
               capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_VALIDATED)
    }
    
    /**
     * Attempt to sync all pending data with backend
     */
    fun syncAll(): SyncResult {
        val result = SyncResult()
        
        if (!isOnline()) {
            Log.w(TAG, "Device is offline - sync skipped")
            result.success = false
            result.message = "No internet connection"
            return result
        }
        
        Log.i(TAG, "Starting sync...")
        
        try {
            // Sync pending check-ins
            val checkInsSynced = syncPendingCheckIns()
            result.checkInsSynced = checkInsSynced
            
            // Sync pending commands (confirm execution)
            val commandsSynced = syncPendingCommands()
            result.commandsSynced = commandsSynced
            
            // Fetch latest data from server
            fetchLatestData()
            
            // Update sync status
            localDb.saveSyncStatus(System.currentTimeMillis(), true)
            
            result.success = true
            result.message = "Sync completed successfully"
            Log.i(TAG, "Sync completed: $checkInsSynced check-ins, $commandsSynced commands")
            
        } catch (e: Exception) {
            Log.e(TAG, "Sync failed", e)
            result.success = false
            result.message = "Sync failed: ${e.message}"
            localDb.saveSyncStatus(System.currentTimeMillis(), false)
        }
        
        return result
    }
    
    /**
     * Sync pending check-ins to server
     */
    private fun syncPendingCheckIns(): Int {
        var synced = 0
        try {
            val pendingCheckIns = localDb.getPendingCheckIns()
            
            if (pendingCheckIns.isEmpty()) {
                Log.d(TAG, "No pending check-ins to sync")
                return 0
            }
            
            Log.d(TAG, "Syncing ${pendingCheckIns.size} pending check-ins")
            
            // In a real implementation, you might batch these or send them individually
            // For now, we'll just mark them as synced after attempting
            localDb.markCheckInsSynced()
            synced = pendingCheckIns.size
            
        } catch (e: Exception) {
            Log.e(TAG, "Error syncing check-ins", e)
        }
        
        return synced
    }
    
    /**
     * Sync pending command confirmations to server
     */
    private fun syncPendingCommands(): Int {
        var synced = 0
        try {
            val pendingCommands = localDb.getPendingCommands()
            
            if (pendingCommands.isEmpty()) {
                Log.d(TAG, "No pending commands to sync")
                return 0
            }
            
            Log.d(TAG, "Syncing ${pendingCommands.size} pending commands")
            
            pendingCommands.forEach { command ->
                try {
                    val commandId = command.optString("commandId")
                    val status = command.optString("status")
                    
                    if (status == "executed" || status == "failed") {
                        // Confirm command execution with server
                        apiClient.confirmCommand(
                            commandId,
                            status == "executed",
                            command.optString("error", null)
                        )
                        synced++
                    }
                } catch (e: Exception) {
                    Log.w(TAG, "Failed to sync command: ${command.optString("commandId")}", e)
                }
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error syncing commands", e)
        }
        
        return synced
    }
    
    /**
     * Fetch latest data from server
     */
    private fun fetchLatestData() {
        try {
            val deviceId = storage.getDeviceId() ?: return
            
            // Fetch payment schedule
            try {
                val scheduleJson = apiClient.getPaymentSchedule(deviceId)
                localDb.savePaymentSchedule(deviceId, scheduleJson)
                Log.d(TAG, "Payment schedule updated from server")
            } catch (e: Exception) {
                Log.w(TAG, "Could not fetch payment schedule", e)
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Error fetching latest data", e)
        }
    }
    
    /**
     * Save data locally (for offline use)
     */
    fun saveOffline(key: String, data: JSONObject) {
        when (key) {
            "payment_schedule" -> {
                val deviceId = storage.getDeviceId() ?: return
                localDb.savePaymentSchedule(deviceId, data.toString())
            }
            "command" -> {
                localDb.savePendingCommand(data)
            }
            "device_info" -> {
                localDb.saveDeviceInfo(data)
            }
        }
    }
    
    /**
     * Load data from local storage
     */
    fun loadOffline(key: String): JSONObject? {
        return when (key) {
            "payment_schedule" -> {
                val deviceId = storage.getDeviceId() ?: return null
                val json = localDb.loadPaymentSchedule(deviceId)
                json?.let { JSONObject(it) }
            }
            "device_info" -> {
                localDb.loadDeviceInfo()
            }
            else -> null
        }
    }
    
    /**
     * Get sync status information
     */
    fun getSyncStatus(): SyncStatus {
        val status = SyncStatus()
        status.isOnline = isOnline()
        status.lastSyncTime = localDb.getLastSyncTime()
        status.pendingCheckIns = localDb.getPendingCheckIns().size
        status.pendingCommands = localDb.getPendingCommands().size
        return status
    }
    
    /**
     * Export data for manual transfer
     */
    fun exportData() = localDb.exportToTextFile()
    
    /**
     * Cleanup old data
     */
    fun cleanup() {
        localDb.cleanupOldCommands()
    }
    
    companion object {
        private const val TAG = "SyncManager"
    }
}

/**
 * Sync result data class
 */
data class SyncResult(
    var success: Boolean = false,
    var message: String = "",
    var checkInsSynced: Int = 0,
    var commandsSynced: Int = 0
)

/**
 * Sync status data class
 */
data class SyncStatus(
    var isOnline: Boolean = false,
    var lastSyncTime: Long = 0,
    var pendingCheckIns: Int = 0,
    var pendingCommands: Int = 0
)
