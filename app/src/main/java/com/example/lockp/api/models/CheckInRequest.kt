package com.example.lockp.api.models

/**
 * Check-in request payload
 */
data class CheckInRequest(
    var deviceId: String? = null,
    var timestamp: Long = 0,
    var isLocked: Boolean = false,
    var appVersion: String? = null
)
