# API Documentation - Phone Financing Lock System

Base URL: `https://api.yourserver.com`

## Authentication

Most endpoints require JWT authentication. Include token in header:
```
Authorization: Bearer <token>
```

## Endpoints

### 1. Register Device

**POST** `/api/devices/register`

Register a new device with the system.

**Request:**
```json
{
  "imei": "123456789012345",
  "androidId": "abc123def456",
  "model": "Samsung Galaxy A52",
  "manufacturer": "Samsung",
  "osVersion": "12",
  "appVersion": "1.0.0"
}
```

**Response:**
```json
{
  "deviceId": "550e8400-e29b-41d4-a716-446655440000",
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "success": true,
  "message": "Device registered successfully"
}
```

**Status Codes:**
- 200: Success
- 400: Invalid request
- 500: Server error

---

### 2. Device Check-In

**POST** `/api/devices/checkin`

Device checks in and receives pending commands.

**Authentication:** Required

**Request:**
```json
{
  "deviceId": "550e8400-e29b-41d4-a716-446655440000",
  "timestamp": 1704067200000,
  "isLocked": false,
  "appVersion": "1.0.0"
}
```

**Response (No Command):**
```json
{
  "commandType": "NONE",
  "timestamp": 1704067200000
}
```

**Response (Lock Command):**
```json
{
  "commandId": "660e8400-e29b-41d4-a716-446655440001",
  "commandType": "LOCK",
  "reason": "Payment overdue - Week 3",
  "paymentDueDate": "2024-01-15",
  "timestamp": 1704067200000,
  "signature": "a7f8d9e6c5b4a3..."
}
```

**Response (Unlock Command):**
```json
{
  "commandId": "770e8400-e29b-41d4-a716-446655440002",
  "commandType": "UNLOCK",
  "reason": "Payment received",
  "timestamp": 1704067200000,
  "signature": "b8g9e0f7d6c5b4..."
}
```

**Status Codes:**
- 200: Success
- 401: Unauthorized
- 404: Device not found

---

### 3. Confirm Command Execution

**POST** `/api/devices/command/confirm`

Device confirms command execution status.

**Authentication:** Required

**Request:**
```json
{
  "commandId": "660e8400-e29b-41d4-a716-446655440001",
  "success": true,
  "error": null,
  "timestamp": 1704067200000
}
```

**Response:**
```json
{
  "success": true
}
```

**Status Codes:**
- 200: Success
- 400: Invalid request
- 401: Unauthorized

---

### 4. Confirm Payment

**POST** `/api/payments/confirm`

Confirm payment received from customer.

**Authentication:** Required (Admin)

**Request:**
```json
{
  "paymentPlanId": "880e8400-e29b-41d4-a716-446655440003",
  "amount": 50.00,
  "dueDate": "2024-01-15T00:00:00Z",
  "weekNumber": 3,
  "transactionReference": "TXN123456789",
  "paymentMethod": "Mobile Money"
}
```

**Response:**
```json
{
  "success": true,
  "paymentId": "990e8400-e29b-41d4-a716-446655440004",
  "message": "Payment confirmed",
  "unlockTriggered": true
}
```

**Status Codes:**
- 200: Success
- 400: Invalid request
- 401: Unauthorized
- 404: Payment plan not found

---

### 5. Manual Unlock

**POST** `/api/devices/{deviceId}/unlock`

Manually unlock a device (admin override).

**Authentication:** Required (Admin role)

**Request:**
```json
{
  "reason": "Customer dispute resolved"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Unlock command created"
}
```

**Status Codes:**
- 200: Success
- 401: Unauthorized
- 403: Forbidden (not admin)
- 404: Device not found

---

### 6. Get Device Status

**GET** `/api/devices/{deviceId}/status`

Get current device status.

**Authentication:** Required

**Response:**
```json
{
  "deviceId": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Active",
  "isLocked": false,
  "lastCheckIn": "2024-01-15T10:30:00Z",
  "paymentPlan": {
    "id": "880e8400-e29b-41d4-a716-446655440003",
    "weeklyAmount": 50.00,
    "paidWeeks": 2,
    "totalWeeks": 20,
    "nextDueDate": "2024-01-22T00:00:00Z"
  }
}
```

**Status Codes:**
- 200: Success
- 401: Unauthorized
- 404: Device not found

---

### 7. Get Payment History

**GET** `/api/payments/plan/{paymentPlanId}`

Get payment history for a payment plan.

**Authentication:** Required

**Response:**
```json
[
  {
    "id": "990e8400-e29b-41d4-a716-446655440004",
    "amount": 50.00,
    "paymentDate": "2024-01-08T14:30:00Z",
    "dueDate": "2024-01-08T00:00:00Z",
    "weekNumber": 2,
    "status": "Paid",
    "transactionReference": "TXN123456789",
    "paymentMethod": "Mobile Money"
  },
  {
    "id": "aa0e8400-e29b-41d4-a716-446655440005",
    "amount": 50.00,
    "paymentDate": "2024-01-01T10:15:00Z",
    "dueDate": "2024-01-01T00:00:00Z",
    "weekNumber": 1,
    "status": "Paid",
    "transactionReference": "TXN123456788",
    "paymentMethod": "Mobile Money"
  }
]
```

**Status Codes:**
- 200: Success
- 401: Unauthorized
- 404: Payment plan not found

---

## Command Types

### LOCK
Device should lock itself and show payment screen.

### UNLOCK
Device should unlock and restore normal operation.

### UPDATE
Device should update to new app version.

### NONE
No action required.

---

## Error Responses

All errors follow this format:

```json
{
  "error": "Error message description"
}
```

Common error codes:
- 400: Bad Request - Invalid input
- 401: Unauthorized - Missing or invalid token
- 403: Forbidden - Insufficient permissions
- 404: Not Found - Resource doesn't exist
- 500: Internal Server Error

---

## Rate Limiting

- Check-in: 1 request per minute per device
- Registration: 10 requests per hour per IP
- Payment confirmation: 100 requests per hour
- Admin endpoints: 1000 requests per hour

Exceeded limits return 429 Too Many Requests.

---

## Security

### Command Signature Verification

All commands include a signature that must be verified:

```
signature = SHA256(commandId + commandType + timestamp + serverKey)
```

Device must:
1. Verify signature matches
2. Check timestamp is recent (< 5 minutes old)
3. Ensure command hasn't been processed before

### Token Expiration

JWT tokens expire after 1 year. Device should handle token refresh.

---

## Webhooks (Optional)

Configure webhooks to receive payment notifications:

**POST** `https://your-webhook-url.com/payment`

```json
{
  "event": "payment.received",
  "paymentId": "990e8400-e29b-41d4-a716-446655440004",
  "deviceId": "550e8400-e29b-41d4-a716-446655440000",
  "amount": 50.00,
  "timestamp": "2024-01-15T14:30:00Z"
}
```
