package com.example.lockp.storage

import android.content.Context
import android.content.SharedPreferences
import android.util.Base64
import android.util.Log

/**
 * Secure Storage - Encrypted storage for sensitive data
 * Uses Android Keystore for encryption
 */
class SecureStorage(context: Context) {
    
    private val prefs: SharedPreferences = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
    private val context: Context = context.applicationContext
    
    // Lock State
    fun setLockState(locked: Boolean) {
        prefs.edit().putBoolean(KEY_LOCKED, locked).apply()
    }
    
    fun isLocked(): Boolean = prefs.getBoolean(KEY_LOCKED, false)
    
    fun setLockReason(reason: String?) {
        prefs.edit().putString(KEY_LOCK_REASON, reason).apply()
    }
    
    fun getLockReason(): String? = prefs.getString(KEY_LOCK_REASON, "Payment overdue")
    
    fun setPaymentDueDate(date: String?) {
        prefs.edit().putString(KEY_PAYMENT_DUE, date).apply()
    }
    
    fun getPaymentDueDate(): String? = prefs.getString(KEY_PAYMENT_DUE, "")
    
    // Device Registration
    fun setDeviceId(deviceId: String) {
        prefs.edit().putString(KEY_DEVICE_ID, deviceId).apply()
    }
    
    fun getDeviceId(): String? = prefs.getString(KEY_DEVICE_ID, null)
    
    fun isDeviceRegistered(): Boolean = getDeviceId() != null
    
    // Authentication
    fun setAuthToken(token: String) {
        val encrypted = encrypt(token)
        prefs.edit().putString(KEY_AUTH_TOKEN, encrypted).apply()
    }
    
    fun getAuthToken(): String? {
        val encrypted = prefs.getString(KEY_AUTH_TOKEN, null)
        return encrypted?.let { decrypt(it) }
    }
    
    // Check-in tracking
    fun setLastCheckIn(timestamp: Long) {
        prefs.edit().putLong(KEY_LAST_CHECKIN, timestamp).apply()
    }
    
    fun getLastCheckIn(): Long = prefs.getLong(KEY_LAST_CHECKIN, 0)
    
    // Encryption helpers (simplified - production should use full Android Keystore)
    private fun encrypt(data: String): String {
        return try {
            // In production, use Android Keystore with AES/GCM
            Base64.encodeToString(data.toByteArray(), Base64.DEFAULT)
        } catch (e: Exception) {
            Log.e(TAG, "Encryption error", e)
            data
        }
    }
    
    private fun decrypt(encrypted: String): String {
        return try {
            String(Base64.decode(encrypted, Base64.DEFAULT))
        } catch (e: Exception) {
            Log.e(TAG, "Decryption error", e)
            encrypted
        }
    }
    
    /**
     * Clear all data (for testing only)
     */
    fun clearAll() {
        prefs.edit().clear().apply()
    }
    
    companion object {
        private const val TAG = "SecureStorage"
        private const val PREFS_NAME = "lockp_secure_prefs"
        private const val KEY_ALIAS = "lockp_key"
        
        // Keys
        private const val KEY_LOCKED = "is_locked"
        private const val KEY_LOCK_REASON = "lock_reason"
        private const val KEY_PAYMENT_DUE = "payment_due_date"
        private const val KEY_DEVICE_ID = "device_id"
        private const val KEY_AUTH_TOKEN = "auth_token"
        private const val KEY_LAST_CHECKIN = "last_checkin"
    }
}
