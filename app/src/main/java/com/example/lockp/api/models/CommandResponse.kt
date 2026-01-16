package com.example.lockp.api.models

/**
 * Command response from server
 */
data class CommandResponse(
    var commandId: String? = null,
    var commandType: String? = null, // LOCK, UNLOCK, UPDATE, NONE
    var reason: String? = null,
    var paymentDueDate: String? = null,
    var timestamp: Long = 0,
    var signature: String? = null
)
