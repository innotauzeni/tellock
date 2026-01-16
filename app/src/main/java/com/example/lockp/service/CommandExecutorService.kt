package com.example.lockp.service

import android.content.Context
import android.util.Log
import com.example.lockp.api.ApiClient
import com.example.lockp.api.models.CommandResponse
import com.example.lockp.controller.LockController
import com.example.lockp.security.SecurityValidator

/**
 * Command Executor Service - Executes commands from server
 */
object CommandExecutorService {
    
    private const val TAG = "CommandExecutor"
    
    /**
     * Execute command from server
     */
    fun executeCommand(context: Context, command: CommandResponse) {
        // Validate command signature
        val validator = SecurityValidator(context)
        if (!validator.validateCommand(command)) {
            Log.e(TAG, "Invalid command signature - rejecting")
            confirmCommand(context, command.commandId, false, "Invalid signature")
            return
        }
        
        // Check command timestamp (prevent replay attacks)
        if (!validator.isCommandTimestampValid(command.timestamp)) {
            Log.e(TAG, "Command timestamp invalid - rejecting")
            confirmCommand(context, command.commandId, false, "Expired command")
            return
        }
        
        // Execute command
        try {
            val lockController = LockController(context)
            
            when (command.commandType) {
                "LOCK" -> {
                    Log.i(TAG, "Executing LOCK command")
                    lockController.lockDevice(
                        command.reason ?: "Payment overdue",
                        command.paymentDueDate ?: ""
                    )
                    confirmCommand(context, command.commandId, true, null)
                }
                
                "UNLOCK" -> {
                    Log.i(TAG, "Executing UNLOCK command")
                    lockController.unlockDevice()
                    confirmCommand(context, command.commandId, true, null)
                }
                
                "UPDATE" -> {
                    Log.i(TAG, "Executing UPDATE command")
                    // Handle app update if needed
                    confirmCommand(context, command.commandId, true, null)
                }
                
                else -> {
                    Log.w(TAG, "Unknown command type: ${command.commandType}")
                }
            }
            
        } catch (e: Exception) {
            Log.e(TAG, "Command execution failed", e)
            confirmCommand(context, command.commandId, false, e.message)
        }
    }
    
    /**
     * Confirm command execution to server
     */
    private fun confirmCommand(context: Context, commandId: String?, success: Boolean, error: String?) {
        Thread {
            try {
                val apiClient = ApiClient(context)
                apiClient.confirmCommand(commandId ?: "", success, error)
            } catch (e: Exception) {
                Log.e(TAG, "Failed to confirm command", e)
            }
        }.start()
    }
}
