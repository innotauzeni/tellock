# Quick Reference Guide

## 🎬 Demo to Clients (Showcase Mode)

### Launch App
```
App opens → Showcase Mode
```

### Navigate Features
```
1️⃣ Enrollment Screen    → Show initial setup
2️⃣ Dashboard            → Show main interface
3️⃣ Payment Schedule     → Show payment list
4️⃣ Sync & Offline       → Show offline capability
🔒 Lock Screen          → Show lock interface
🔓 Manual Unlock        → Show unlock process
⏰ Payment Reminder     → Trigger notification
🔒 Simulate Lock        → Demo automatic lock
```

### Exit
```
❌ Exit Showcase → Clean up and close
```

## 🔓 Manual Unlock Process

### Shop Staff Steps
```
1. Customer brings locked phone
2. Verify payment in admin panel
3. Generate unlock code:
   - Device: Select device
   - Payment: Enter number
   - Reason: "Paid at shop"
   - Click Generate
   - Code appears: A3F7E2

4. On phone:
   - Tap lock message 5 times
   - Manual unlock button appears
   - Enter payment number: 2
   - Enter code: A3F7E2
   - Tap Unlock

5. Phone unlocks
6. Code marked as used (cannot reuse)
```

## 🔑 Unlock Codes

### Master Code (Testing)
```
Code: UNLOCK2026
Use: Any device, any payment
Valid: Always
Note: Change in production!
```

### One-Time Codes
```
Format: 6 characters (e.g., A3F7E2)
Valid: 24 hours
Use: Once only
Tracked: Full audit trail
```

## 📡 API Endpoints

### Generate Unlock Code
```
POST /api/unlockcode/generate
Body: {
  "deviceId": "guid",
  "paymentNumber": 2,
  "reason": "Customer paid at shop"
}
```

### Verify Unlock Code
```
POST /api/unlockcode/verify
Body: {
  "code": "A3F7E2",
  "deviceId": "guid"
}
```

### Audit Trail
```
GET /api/unlockcode/audit?deviceId=guid&days=30
GET /api/unlockcode/device/{deviceId}
```

## 🔧 Configuration

### Android App
```kotlin
// AutoLockService.kt
CHECK_INTERVAL = 1 hour
REMINDER_DAYS = 5

// ManualUnlockActivity.kt
MASTER_UNLOCK_CODE = "UNLOCK2026"  // Change!
SECRET_SALT = "LockP_Secret_2026"  // Change!

// ApiClient.kt
BASE_URL = "http://10.0.2.2:5000"  // Update!
```

### Backend
```csharp
// UnlockCodeController.cs
SECRET_SALT = "LockP_Secret_2026"  // Must match Android!
CODE_EXPIRY = 24 hours
```

## 🐛 Troubleshooting

### Showcase Mode Not Working
```bash
# Check if activity registered
adb shell dumpsys package com.example.lockp | grep ShowcaseActivity

# Force launch
adb shell am start -n com.example.lockp/.ui.ShowcaseActivity
```

### Unlock Code Not Working
```bash
# Check logs
adb logcat | grep ManualUnlockActivity

# Verify backend
curl -X POST http://localhost:5000/api/unlockcode/verify \
  -H "Content-Type: application/json" \
  -d '{"code":"A3F7E2","deviceId":"guid"}'
```

### Payment Reminders Not Showing
```bash
# Check notification permission
adb shell dumpsys notification

# Trigger manually
adb shell am startservice com.example.lockp/.service.AutoLockService
```

## 📊 Audit Trail Query

### View All Unlock Codes
```sql
SELECT 
    Code,
    DeviceId,
    PaymentNumber,
    GeneratedByUserName,
    GeneratedAt,
    IsUsed,
    UsedAt,
    ExpiresAt,
    CASE 
        WHEN IsUsed = 1 THEN 'Used'
        WHEN ExpiresAt < GETUTCDATE() THEN 'Expired'
        ELSE 'Active'
    END AS Status
FROM UnlockCodes
ORDER BY GeneratedAt DESC;
```

### View Device Unlock History
```sql
SELECT 
    u.Code,
    u.PaymentNumber,
    u.GeneratedByUserName,
    u.GeneratedAt,
    u.UsedAt,
    d.Model AS DeviceModel,
    c.Name AS CustomerName
FROM UnlockCodes u
JOIN Devices d ON u.DeviceId = d.Id
JOIN Customers c ON d.CustomerId = c.Id
WHERE u.DeviceId = 'device-guid'
ORDER BY u.GeneratedAt DESC;
```

## 🎯 Common Scenarios

### Scenario: Demo to Client
```
1. Launch app (Showcase Mode)
2. Show enrollment
3. Show dashboard
4. Simulate reminder
5. Simulate lock
6. Show manual unlock
7. Exit showcase
```

### Scenario: Customer Pays at Shop
```
1. Verify payment
2. Generate unlock code
3. Give code to customer
4. Customer unlocks phone
5. Code expires/used
```

### Scenario: Customer Pays Online
```
1. Customer makes payment
2. Backend updates status
3. Phone checks in
4. Receives unlock command
5. Phone unlocks automatically
```

## 📱 Testing Commands

### Install App
```bash
./gradlew installDebug
```

### View Logs
```bash
adb logcat | grep -E "AutoLockService|ManualUnlock|ShowcaseActivity"
```

### Trigger Check
```bash
adb shell am startservice com.example.lockp/.service.AutoLockService
```

### Launch Showcase
```bash
adb shell am start -n com.example.lockp/.ui.ShowcaseActivity
```

### Check Payment Schedule
```bash
adb shell cat /data/data/com.example.lockp/files/.payment_schedule
```

## 🔒 Security Checklist

### Before Production
- [ ] Change MASTER_UNLOCK_CODE
- [ ] Change SECRET_SALT (both Android and Backend)
- [ ] Update API URL
- [ ] Set up HTTPS
- [ ] Configure firewall
- [ ] Test unlock codes
- [ ] Test audit trail
- [ ] Backup database

### Regular Maintenance
- [ ] Review audit trail weekly
- [ ] Check for expired codes
- [ ] Monitor unlock patterns
- [ ] Update payment schedules
- [ ] Test offline mode
- [ ] Verify reminders working

## 📞 Quick Support

### App Not Working
1. Check Device Owner status
2. Check internet connection
3. Check backend running
4. Check API URL
5. View logcat

### Unlock Not Working
1. Verify code not expired
2. Verify code not used
3. Check backend connection
4. Try master code
5. Check audit trail

### Demo Not Working
1. Reinstall app
2. Clear app data
3. Check Showcase activity
4. View logs
5. Test on different device

---

**Keep this guide handy for quick reference!**
