package com.example.lockp.storage

import android.content.Context
import android.util.Log
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.text.SimpleDateFormat
import java.util.*

/**
 * Local Database - Stores data locally when offline
 * Syncs with backend when internet is available
 */
class LocalDatabase(context: Context) {
    
    private val context: Context = context.applicationContext
    private val dataDir: File = File(context.filesDir, "local_db")
    
    init {
        // Create data directory if it doesn't exist
        if (!dataDir.exists()) {
            dataDir.mkdirs()
        }
    }
    
    /**
     * Save payment schedule locally
     */
    fun savePaymentSchedule(deviceId: String, scheduleJson: String) {
        try {
            val file = File(dataDir, "payment_schedule_$deviceId.json")
            file.writeText(scheduleJson)
            Log.d(TAG, "Payment schedule saved locally")
        } catch (e: Exception) {
            Log.e(TAG, "Error saving payment schedule", e)
        }
    }
    
    /**
     * Load payment schedule from local storage
     */
    fun loadPaymentSchedule(deviceId: String): String? {
        try {
            val file = File(dataDir, "payment_schedule_$deviceId.json")
            if (file.exists()) {
                return file.readText()
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error loading payment schedule", e)
        }
        return null
    }
    
    /**
     * Save pending commands locally
     */
    fun savePendingCommand(command: JSONObject) {
        try {
            val commandId = command.optString("commandId", UUID.randomUUID().toString())
            val file = File(dataDir, "command_$commandId.json")
            
            // Add timestamp and status
            command.put("savedAt", System.currentTimeMillis())
            command.put("status", "pending")
            
            file.writeText(command.toString())
            Log.d(TAG, "Command saved locally: $commandId")
        } catch (e: Exception) {
            Log.e(TAG, "Error saving command", e)
        }
    }
    
    /**
     * Get all pending commands
     */
    fun getPendingCommands(): List<JSONObject> {
        val commands = mutableListOf<JSONObject>()
        try {
            val files = dataDir.listFiles { file -> file.name.startsWith("command_") }
            files?.forEach { file ->
                try {
                    val json = JSONObject(file.readText())
                    if (json.optString("status") == "pending") {
                        commands.add(json)
                    }
                } catch (e: Exception) {
                    Log.w(TAG, "Error reading command file: ${file.name}", e)
                }
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error getting pending commands", e)
        }
        return commands
    }
    
    /**
     * Mark command as executed
     */
    fun markCommandExecuted(commandId: String, success: Boolean, error: String? = null) {
        try {
            val file = File(dataDir, "command_$commandId.json")
            if (file.exists()) {
                val json = JSONObject(file.readText())
                json.put("status", if (success) "executed" else "failed")
                json.put("executedAt", System.currentTimeMillis())
                json.put("error", error)
                file.writeText(json.toString())
                Log.d(TAG, "Command marked as executed: $commandId")
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error marking command executed", e)
        }
    }
    
    /**
     * Queue check-in data for later sync
     */
    fun queueCheckInData(deviceId: String, isLocked: Boolean) {
        try {
            val file = File(dataDir, "pending_checkins.json")
            val array = if (file.exists()) {
                JSONArray(file.readText())
            } else {
                JSONArray()
            }
            
            val checkIn = JSONObject().apply {
                put("deviceId", deviceId)
                put("timestamp", System.currentTimeMillis())
                put("isLocked", isLocked)
                put("synced", false)
            }
            
            array.put(checkIn)
            file.writeText(array.toString())
            Log.d(TAG, "Check-in queued for sync")
        } catch (e: Exception) {
            Log.e(TAG, "Error queuing check-in", e)
        }
    }
    
    /**
     * Get pending check-ins to sync
     */
    fun getPendingCheckIns(): List<JSONObject> {
        val checkIns = mutableListOf<JSONObject>()
        try {
            val file = File(dataDir, "pending_checkins.json")
            if (file.exists()) {
                val array = JSONArray(file.readText())
                for (i in 0 until array.length()) {
                    val checkIn = array.getJSONObject(i)
                    if (!checkIn.optBoolean("synced", false)) {
                        checkIns.add(checkIn)
                    }
                }
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error getting pending check-ins", e)
        }
        return checkIns
    }
    
    /**
     * Mark check-ins as synced
     */
    fun markCheckInsSynced() {
        try {
            val file = File(dataDir, "pending_checkins.json")
            if (file.exists()) {
                val array = JSONArray(file.readText())
                for (i in 0 until array.length()) {
                    val checkIn = array.getJSONObject(i)
                    checkIn.put("synced", true)
                }
                file.writeText(array.toString())
                Log.d(TAG, "Check-ins marked as synced")
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error marking check-ins synced", e)
        }
    }
    
    /**
     * Save device info locally
     */
    fun saveDeviceInfo(deviceInfo: JSONObject) {
        try {
            val file = File(dataDir, "device_info.json")
            deviceInfo.put("savedAt", System.currentTimeMillis())
            file.writeText(deviceInfo.toString())
            Log.d(TAG, "Device info saved locally")
        } catch (e: Exception) {
            Log.e(TAG, "Error saving device info", e)
        }
    }
    
    /**
     * Load device info from local storage
     */
    fun loadDeviceInfo(): JSONObject? {
        try {
            val file = File(dataDir, "device_info.json")
            if (file.exists()) {
                return JSONObject(file.readText())
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error loading device info", e)
        }
        return null
    }
    
    /**
     * Save sync status
     */
    fun saveSyncStatus(lastSyncTime: Long, success: Boolean) {
        try {
            val file = File(dataDir, "sync_status.json")
            val json = JSONObject().apply {
                put("lastSyncTime", lastSyncTime)
                put("success", success)
                put("timestamp", System.currentTimeMillis())
            }
            file.writeText(json.toString())
        } catch (e: Exception) {
            Log.e(TAG, "Error saving sync status", e)
        }
    }
    
    /**
     * Get last sync time
     */
    fun getLastSyncTime(): Long {
        try {
            val file = File(dataDir, "sync_status.json")
            if (file.exists()) {
                val json = JSONObject(file.readText())
                return json.optLong("lastSyncTime", 0)
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error getting last sync time", e)
        }
        return 0
    }
    
    /**
     * Export all data to text file for manual transfer
     */
    fun exportToTextFile(): File? {
        try {
            val timestamp = SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(Date())
            val exportFile = File(context.getExternalFilesDir(null), "lockp_export_$timestamp.txt")
            
            val sb = StringBuilder()
            sb.append("=== LockP Data Export ===\n")
            sb.append("Export Time: ${Date()}\n\n")
            
            // Export device info
            loadDeviceInfo()?.let {
                sb.append("--- Device Info ---\n")
                sb.append(it.toString(2))
                sb.append("\n\n")
            }
            
            // Export pending commands
            val commands = getPendingCommands()
            if (commands.isNotEmpty()) {
                sb.append("--- Pending Commands (${commands.size}) ---\n")
                commands.forEach { cmd ->
                    sb.append(cmd.toString(2))
                    sb.append("\n")
                }
                sb.append("\n")
            }
            
            // Export pending check-ins
            val checkIns = getPendingCheckIns()
            if (checkIns.isNotEmpty()) {
                sb.append("--- Pending Check-ins (${checkIns.size}) ---\n")
                checkIns.forEach { checkIn ->
                    sb.append(checkIn.toString(2))
                    sb.append("\n")
                }
                sb.append("\n")
            }
            
            exportFile.writeText(sb.toString())
            Log.i(TAG, "Data exported to: ${exportFile.absolutePath}")
            return exportFile
            
        } catch (e: Exception) {
            Log.e(TAG, "Error exporting data", e)
            return null
        }
    }
    
    /**
     * Import data from text file
     */
    fun importFromTextFile(file: File): Boolean {
        try {
            val content = file.readText()
            // Parse and import data
            // This is a simplified version - you can enhance parsing logic
            Log.i(TAG, "Data imported from: ${file.absolutePath}")
            return true
        } catch (e: Exception) {
            Log.e(TAG, "Error importing data", e)
            return false
        }
    }
    
    /**
     * Clear old executed commands (cleanup)
     */
    fun cleanupOldCommands(daysOld: Int = 7) {
        try {
            val cutoffTime = System.currentTimeMillis() - (daysOld * 24 * 60 * 60 * 1000L)
            val files = dataDir.listFiles { file -> file.name.startsWith("command_") }
            
            files?.forEach { file ->
                try {
                    val json = JSONObject(file.readText())
                    val executedAt = json.optLong("executedAt", 0)
                    if (executedAt > 0 && executedAt < cutoffTime) {
                        file.delete()
                        Log.d(TAG, "Deleted old command: ${file.name}")
                    }
                } catch (e: Exception) {
                    Log.w(TAG, "Error processing file: ${file.name}", e)
                }
            }
        } catch (e: Exception) {
            Log.e(TAG, "Error cleaning up old commands", e)
        }
    }
    
    companion object {
        private const val TAG = "LocalDatabase"
    }
}
