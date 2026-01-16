package com.example.lockp.api

import android.content.Context
import android.util.Log
import com.example.lockp.api.models.*
import com.example.lockp.storage.LocalDatabase
import com.example.lockp.storage.SecureStorage
import com.example.lockp.sync.SyncManager
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.io.OutputStream
import java.net.HttpURLConnection
import java.net.URL
import java.nio.charset.StandardCharsets

/**
 * API Client - Handles all communication with backend server
 * Works offline with local storage and syncs when online
 */
class ApiClient(context: Context) {
    
    private val context: Context = context.applicationContext
    private val storage: SecureStorage = SecureStorage(context)
    private val localDb: LocalDatabase = LocalDatabase(context)
    private val syncManager: SyncManager = SyncManager(context)
    
    /**
     * Register device with backend
     */
    fun registerDevice(deviceInfo: DeviceInfo): String {
        // Save device info locally first
        val deviceInfoJson = JSONObject().apply {
            put("imei", deviceInfo.imei)
            put("androidId", deviceInfo.androidId)
            put("model", deviceInfo.model)
            put("manufacturer", deviceInfo.manufacturer)
            put("osVersion", deviceInfo.osVersion)
            put("appVersion", deviceInfo.appVersion)
        }
        localDb.saveDeviceInfo(deviceInfoJson)
        
        // Try to register online
        if (!syncManager.isOnline()) {
            Log.w(TAG, "Offline - device info saved locally, will sync later")
            // Generate temporary device ID for offline use
            val tempDeviceId = "OFFLINE_${deviceInfo.androidId}"
            storage.setDeviceId(tempDeviceId)
            return tempDeviceId
        }
        
        try {
            val json = JSONObject().apply {
                put("imei", deviceInfo.imei)
                put("androidId", deviceInfo.androidId)
                put("model", deviceInfo.model)
                put("manufacturer", deviceInfo.manufacturer)
                put("osVersion", deviceInfo.osVersion)
                put("appVersion", deviceInfo.appVersion)
            }
            
            val response = post("/api/devices/register", json.toString(), null)
            val responseJson = JSONObject(response)
            
            val deviceId = responseJson.getString("deviceId")
            val token = responseJson.getString("token")
            
            // Save credentials
            storage.setDeviceId(deviceId)
            storage.setAuthToken(token)
            
            return deviceId
        } catch (e: Exception) {
            Log.e(TAG, "Registration failed, working offline", e)
            // Generate temporary device ID for offline use
            val tempDeviceId = "OFFLINE_${deviceInfo.androidId}"
            storage.setDeviceId(tempDeviceId)
            return tempDeviceId
        }
    }
    
    /**
     * Check in with server and get commands
     */
    fun checkIn(request: CheckInRequest): CommandResponse {
        // Queue check-in locally
        val deviceId = request.deviceId ?: ""
        localDb.queueCheckInData(deviceId, request.isLocked)
        
        // Try online check-in
        if (!syncManager.isOnline()) {
            Log.w(TAG, "Offline - check-in queued, using local commands")
            return getLocalCommand()
        }
        
        try {
            val json = JSONObject().apply {
                put("deviceId", request.deviceId)
                put("timestamp", request.timestamp)
                put("isLocked", request.isLocked)
                put("appVersion", request.appVersion)
            }
            
            val token = storage.getAuthToken()
            val response = post("/api/devices/checkin", json.toString(), token)
            
            val commandResponse = parseCommandResponse(response)
            
            // Save command locally
            if (commandResponse.commandType != "NONE") {
                val commandJson = JSONObject().apply {
                    put("commandId", commandResponse.commandId)
                    put("commandType", commandResponse.commandType)
                    put("reason", commandResponse.reason)
                    put("paymentDueDate", commandResponse.paymentDueDate)
                    put("timestamp", commandResponse.timestamp)
                    put("signature", commandResponse.signature)
                }
                localDb.savePendingCommand(commandJson)
            }
            
            // Attempt to sync pending data
            syncManager.syncAll()
            
            return commandResponse
            
        } catch (e: Exception) {
            Log.e(TAG, "Check-in failed, using local commands", e)
            return getLocalCommand()
        }
    }
    
    /**
     * Get command from local storage (offline mode)
     */
    private fun getLocalCommand(): CommandResponse {
        val commands = localDb.getPendingCommands()
        
        // Return first pending command or NONE
        return if (commands.isNotEmpty()) {
            val cmd = commands[0]
            CommandResponse(
                commandId = cmd.optString("commandId"),
                commandType = cmd.optString("commandType", "NONE"),
                reason = cmd.optString("reason"),
                paymentDueDate = cmd.optString("paymentDueDate"),
                timestamp = cmd.optLong("timestamp"),
                signature = cmd.optString("signature")
            )
        } else {
            CommandResponse(
                commandId = "",
                commandType = "NONE",
                reason = null,
                paymentDueDate = null,
                timestamp = System.currentTimeMillis(),
                signature = null
            )
        }
    }
    
    /**
     * Confirm command execution
     */
    fun confirmCommand(commandId: String, success: Boolean, error: String?) {
        // Mark locally first
        localDb.markCommandExecuted(commandId, success, error)
        
        // Try to confirm online
        if (!syncManager.isOnline()) {
            Log.w(TAG, "Offline - command confirmation saved locally")
            return
        }
        
        try {
            val json = JSONObject().apply {
                put("commandId", commandId)
                put("success", success)
                put("error", error)
                put("timestamp", System.currentTimeMillis())
            }
            
            val token = storage.getAuthToken()
            post("/api/devices/command/confirm", json.toString(), token)
            
        } catch (e: Exception) {
            Log.w(TAG, "Could not confirm command online, will sync later", e)
        }
    }
    
    /**
     * Get payment schedule for device
     */
    fun getPaymentSchedule(deviceId: String): String {
        // Try to get from server
        if (syncManager.isOnline()) {
            try {
                val token = storage.getAuthToken()
                val response = get("/api/paymentschedule/device/$deviceId", token)
                
                // Save locally
                localDb.savePaymentSchedule(deviceId, response)
                
                return response
            } catch (e: Exception) {
                Log.w(TAG, "Could not fetch payment schedule online, using local", e)
            }
        }
        
        // Fall back to local storage
        val localSchedule = localDb.loadPaymentSchedule(deviceId)
        if (localSchedule != null) {
            Log.d(TAG, "Using local payment schedule")
            return localSchedule
        }
        
        // Return empty schedule if nothing available
        return "{\"payments\":[]}"
    }
    
    /**
     * Parse command response
     */
    private fun parseCommandResponse(json: String): CommandResponse {
        val obj = JSONObject(json)
        
        return CommandResponse(
            commandId = obj.optString("commandId"),
            commandType = obj.optString("commandType", "NONE"),
            reason = obj.optString("reason"),
            paymentDueDate = obj.optString("paymentDueDate"),
            timestamp = obj.optLong("timestamp"),
            signature = obj.optString("signature")
        )
    }
    
    /**
     * Make POST request
     */
    private fun post(endpoint: String, jsonBody: String, authToken: String?): String {
        val url = URL(BASE_URL + endpoint)
        Log.d(TAG, "POST $url")
        
        val conn = url.openConnection() as HttpURLConnection
        
        try {
            conn.requestMethod = "POST"
            conn.setRequestProperty("Content-Type", "application/json")
            conn.setRequestProperty("Accept", "application/json")
            
            authToken?.let {
                conn.setRequestProperty("Authorization", "Bearer $it")
            }
            
            conn.doOutput = true
            conn.connectTimeout = TIMEOUT
            conn.readTimeout = TIMEOUT
            
            // Write body
            conn.outputStream.use { os ->
                val input = jsonBody.toByteArray(StandardCharsets.UTF_8)
                os.write(input, 0, input.size)
            }
            
            // Read response
            val responseCode = conn.responseCode
            Log.d(TAG, "Response code: $responseCode")
            
            return if (responseCode in 200..299) {
                val response = readResponse(conn)
                Log.d(TAG, "Response: $response")
                response
            } else {
                val error = readError(conn)
                Log.e(TAG, "Error response: $error")
                throw Exception("HTTP $responseCode: $error")
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Request failed", e)
            throw Exception("API request failed: ${e.message}. Check if backend is running at $BASE_URL")
        } finally {
            conn.disconnect()
        }
    }
    
    /**
     * Make GET request
     */
    private fun get(endpoint: String, authToken: String?): String {
        val url = URL(BASE_URL + endpoint)
        val conn = url.openConnection() as HttpURLConnection
        
        try {
            conn.requestMethod = "GET"
            conn.setRequestProperty("Accept", "application/json")
            
            authToken?.let {
                conn.setRequestProperty("Authorization", "Bearer $it")
            }
            
            conn.connectTimeout = TIMEOUT
            conn.readTimeout = TIMEOUT
            
            // Read response
            val responseCode = conn.responseCode
            
            return if (responseCode in 200..299) {
                readResponse(conn)
            } else {
                val error = readError(conn)
                throw Exception("HTTP $responseCode: $error")
            }
            
        } finally {
            conn.disconnect()
        }
    }
    
    /**
     * Read successful response
     */
    private fun readResponse(conn: HttpURLConnection): String {
        return conn.inputStream.bufferedReader(StandardCharsets.UTF_8).use { it.readText() }
    }
    
    /**
     * Read error response
     */
    private fun readError(conn: HttpURLConnection): String {
        return try {
            conn.errorStream.bufferedReader(StandardCharsets.UTF_8).use { it.readText() }
        } catch (e: Exception) {
            "Unknown error"
        }
    }
    
    companion object {
        private const val TAG = "ApiClient"
        // TODO: Update this to your actual backend URL
        // For local development on emulator: "http://10.0.2.2:5000"
        // For local development on physical device: "http://YOUR_COMPUTER_IP:5000"
        // For production: "https://your-production-server.com"
        private const val BASE_URL = "http://10.0.2.2:5000" // Default for Android Emulator
        private const val TIMEOUT = 30000 // 30 seconds
    }
}
