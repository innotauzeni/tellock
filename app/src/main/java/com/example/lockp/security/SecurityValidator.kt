package com.example.lockp.security

import android.content.Context
import android.util.Log
import com.example.lockp.api.models.CommandResponse
import java.io.File
import java.security.MessageDigest

/**
 * Security Validator - Validates commands and detects security threats
 */
class SecurityValidator(context: Context) {
    
    private val context: Context = context.applicationContext
    
    /**
     * Validate command signature
     */
    fun validateCommand(command: CommandResponse): Boolean {
        if (command.signature == null) {
            return false
        }
        
        // Check for replay attack
        if (processedCommands.contains(command.commandId)) {
            Log.w(TAG, "Command already processed - replay attack detected")
            return false
        }
        
        return try {
            // In production: verify signature using server's public key
            // For now, basic validation
            val expectedSignature = generateSignature(
                command.commandId ?: "",
                command.commandType ?: "",
                command.timestamp
            )
            
            val valid = command.signature == expectedSignature
            
            if (valid) {
                // Mark command as processed
                processedCommands.add(command.commandId)
                
                // Clean up old commands (prevent memory leak)
                if (processedCommands.size > 1000) {
                    processedCommands.clear()
                }
            }
            
            valid
            
        } catch (e: Exception) {
            Log.e(TAG, "Signature validation error", e)
            false
        }
    }
    
    /**
     * Check if command timestamp is valid
     */
    fun isCommandTimestampValid(timestamp: Long): Boolean {
        val now = System.currentTimeMillis()
        val age = now - timestamp
        
        // Command must not be too old
        if (age > MAX_COMMAND_AGE) {
            Log.w(TAG, "Command too old: ${age}ms")
            return false
        }
        
        // Command must not be from the future (allow 1 minute clock skew)
        if (age < -60000) {
            Log.w(TAG, "Command from future: ${age}ms")
            return false
        }
        
        return true
    }
    
    /**
     * Detect if device is rooted
     */
    fun isDeviceRooted(): Boolean {
        // Check for common root indicators
        val rootPaths = arrayOf(
            "/system/app/Superuser.apk",
            "/sbin/su",
            "/system/bin/su",
            "/system/xbin/su",
            "/data/local/xbin/su",
            "/data/local/bin/su",
            "/system/sd/xbin/su",
            "/system/bin/failsafe/su",
            "/data/local/su"
        )
        
        for (path in rootPaths) {
            if (File(path).exists()) {
                Log.w(TAG, "Root detected: $path")
                return true
            }
        }
        
        return false
    }
    
    /**
     * Detect if debugger is attached
     */
    fun isDebuggerAttached(): Boolean {
        return android.os.Debug.isDebuggerConnected()
    }
    
    /**
     * Generate signature (simplified - production should use proper crypto)
     */
    private fun generateSignature(commandId: String, commandType: String, timestamp: Long): String {
        return try {
            val data = "$commandId$commandType$timestamp$SERVER_PUBLIC_KEY"
            val digest = MessageDigest.getInstance("SHA-256")
            val hash = digest.digest(data.toByteArray())
            
            hash.joinToString("") { "%02x".format(it) }
            
        } catch (e: Exception) {
            Log.e(TAG, "Signature generation error", e)
            ""
        }
    }
    
    companion object {
        private const val TAG = "SecurityValidator"
        private const val MAX_COMMAND_AGE = 5 * 60 * 1000L // 5 minutes
        private const val SERVER_PUBLIC_KEY = "YOUR_SERVER_PUBLIC_KEY" // Configure this
        
        private val processedCommands = mutableSetOf<String?>()
    }
}
