package com.example.lockp.api.models

/**
 * Device information for registration
 */
data class DeviceInfo(
    var imei: String? = null,
    var androidId: String? = null,
    var model: String? = null,
    var manufacturer: String? = null,
    var osVersion: String? = null,
    var appVersion: String? = null
)
