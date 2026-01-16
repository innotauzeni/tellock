# Automatic Offline Payment Lock System

## Overview

The phone now **automatically locks when payment is overdue** - **NO INTERNET REQUIRED**. The system downloads the payment schedule once during enrollment and checks dates automatically in the background.

## How It Works

### 1. Initial Setup (Requires Internet - ONE TIME ONLY)

```
Customer comes to shop
↓
You give them the phone
↓
Phone shows enrollment screen
↓
Customer enrolls (requires internet this ONE time)
↓
System downloads FULL payment schedule
↓
Schedule saved in hidden file on phone
↓
Done! Phone works offline from now on
```

### 2. Automatic Background Checking (NO INTERNET NEEDED)

```
Every hour, automatically:
↓
App wakes up in background
↓
Reads local payment schedule file
↓
Checks today's date vs payment due date
↓
If payment overdue → LOCK PHONE immediately
↓
If payment OK → Do nothing, check again in 1 hour
```

### 3. Customer Experience

**Customer doesn't need to do ANYTHING:**
- No manual checks
- No internet required
- No buttons to press
- Phone locks automatically when payment is late

## Key Features

### ✅ Fully Automatic
- Checks payment dates every hour
- Locks phone automatically when overdue
- Works even if phone is off (checks on boot)
- Customer cannot bypass

### ✅ Works Completely Offline
- No internet needed after enrollment
- Payment schedule stored locally
- All checks happen on device
- Perfect for customers without data

### ✅ Survives Reboot
- Starts automatically when phone boots
- Continues checking after restart
- Lock state persists
- Cannot be disabled by customer

## Setup Process

### Step 1: Prepare Phone (In Shop - With Internet)

1. Install the LockP app
2. Set as Device Owner:
   ```bash
   adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver
   ```
3. Open app - enrollment screen appears

### Step 2: Customer Enrollment (In Shop - With Internet)

1. Customer opens app
2. Taps "Enroll Device"
3. System:
   - Registers device with backend
   - **Downloads full payment schedule**
   - **Saves schedule to hidden local file**
   - Starts automatic checking service
4. Shows success message
5. Done! Customer can take phone

### Step 3: Automatic Operation (Customer's Home - NO INTERNET)

Phone now works automatically:
- Checks payment dates every hour
- Locks if payment overdue
- No customer action needed
- No internet required

## Payment Schedule File

### Location
```
/data/data/com.example.lockp/files/.payment_schedule
```

### Format (Hidden JSON File)
```json
{
  "deviceId": "abc123",
  "customerId": "cust456",
  "phoneModel": "Samsung Galaxy A14",
  "totalAmount": 5000.00,
  "payments": [
    {
      "paymentNumber": 1,
      "dueDate": "2026-02-15",
      "amount": 500.00,
      "status": "paid"
    },
    {
      "paymentNumber": 2,
      "dueDate": "2026-03-15",
      "amount": 500.00,
      "status": "pending"
    },
    ...
  ]
}
```

### Security
- Hidden file (starts with .)
- Stored in app's private directory
- Only accessible by LockP app
- Cannot be edited by customer
- Deleted only if app uninstalled

## Automatic Lock Logic

### Check Frequency
- **Every 1 hour** while phone is on
- **On boot** when phone starts
- **Immediately** after enrollment

### Lock Decision
```
Current Date: 2026-03-20
Next Payment Due: 2026-03-15
Status: pending

→ Payment is 5 days overdue
→ LOCK PHONE IMMEDIATELY
```

### Lock Message Shown to Customer
```
📱 Payment Required

Payment #2 overdue
Due: Mar 15, 2026
Amount: $500.00

Please make payment to unlock your phone.
Contact: [Shop Phone Number]
```

## Unlocking Process

### When Customer Pays

**Option 1: Automatic (If Customer Has Internet)**
```
Customer makes payment
↓
Backend updates payment status
↓
Phone checks in (when online)
↓
Receives unlock command
↓
Phone unlocks automatically
```

**Option 2: Manual (If Customer Has No Internet)**
```
Customer makes payment at shop
↓
You verify payment in admin panel
↓
You send unlock command
↓
Customer connects to WiFi
↓
Phone checks in
↓
Phone unlocks
```

**Option 3: Emergency (Customer at Shop)**
```
Customer brings phone to shop
↓
You verify payment
↓
You connect phone to shop WiFi
↓
Send unlock command
↓
Phone unlocks immediately
```

## Technical Details

### Components

**PaymentScheduleManager.kt**
- Manages local payment schedule file
- Checks if payment is overdue
- Calculates days until next payment
- Marks payments as paid

**AutoLockService.kt**
- Background service
- Runs every hour
- Checks payment dates
- Locks phone if overdue
- Schedules next check

**BootReceiver.kt**
- Starts on phone boot
- Launches AutoLockService
- Restores lock state
- Ensures continuous operation

### Background Execution

Uses Android AlarmManager:
```kotlin
// Wakes up every hour
AlarmManager.setExactAndAllowWhileIdle(
    AlarmManager.RTC_WAKEUP,
    triggerTime,
    pendingIntent
)
```

Benefits:
- Works even in Doze mode
- Survives app being killed
- Minimal battery impact
- Reliable execution

## Testing

### Test Scenario 1: Overdue Payment

1. Enroll device
2. Manually edit payment schedule (for testing):
   ```kotlin
   // Set due date to yesterday
   "dueDate": "2026-01-14"
   ```
3. Wait 1 hour OR restart phone
4. Phone should lock automatically

### Test Scenario 2: Upcoming Payment

1. Enroll device
2. Check payment schedule
3. Wait until check time
4. Phone should remain unlocked
5. Check logs: "Payment check OK - X days until next payment"

### Test Scenario 3: Offline Operation

1. Enroll device (with internet)
2. Turn off WiFi and mobile data
3. Wait 1 hour
4. Phone still checks and locks if needed
5. No internet required!

## Logs

### Check Logcat
```bash
adb logcat | grep -E "AutoLockService|PaymentScheduleManager"
```

### Expected Logs

**Normal Check:**
```
AutoLockService: Auto lock service started - checking payment status
PaymentScheduleManager: Payment check OK - 10 days until next payment
AutoLockService: Next auto-check scheduled in 1 hour
```

**Overdue Payment:**
```
AutoLockService: Auto lock service started - checking payment status
PaymentScheduleManager: Payment #2 is overdue
AutoLockService: PAYMENT OVERDUE - LOCKING DEVICE
LockController: Locking device: Payment #2 overdue...
```

## Advantages

### For You (Shop Owner)
- ✅ No customer action required
- ✅ Works without internet
- ✅ Automatic enforcement
- ✅ Cannot be bypassed
- ✅ Reliable payment collection

### For Customer
- ✅ No manual checks needed
- ✅ No internet cost
- ✅ Clear payment reminders
- ✅ Simple unlock process
- ✅ Fair and transparent

## Important Notes

### Internet Requirements

**Required (ONE TIME):**
- Initial enrollment
- Downloading payment schedule

**Optional (For Convenience):**
- Automatic unlock after payment
- Syncing payment status
- Remote commands

**Never Required:**
- Payment date checking
- Automatic locking
- Lock enforcement
- Daily operation

### Battery Impact
- Minimal (checks once per hour)
- Uses efficient AlarmManager
- No constant background running
- Optimized for battery life

### Customer Cannot Bypass

Even if customer:
- Turns off internet ✗
- Clears app data ✗ (requires Device Owner)
- Force stops app ✗ (restarts on boot)
- Restarts phone ✗ (service starts automatically)
- Uninstalls app ✗ (requires Device Owner)

## Troubleshooting

### Phone Not Locking When Overdue

1. Check if payment schedule exists:
   ```bash
   adb shell ls /data/data/com.example.lockp/files/.payment_schedule
   ```

2. Check service is running:
   ```bash
   adb logcat | grep AutoLockService
   ```

3. Trigger manual check:
   ```bash
   adb shell am startservice com.example.lockp/.service.AutoLockService
   ```

### Payment Schedule Not Downloaded

1. Check internet during enrollment
2. Verify backend is running
3. Check enrollment logs
4. Re-enroll device

### Service Not Starting on Boot

1. Check RECEIVE_BOOT_COMPLETED permission
2. Verify BootReceiver in manifest
3. Check device battery optimization settings
4. Test manually: Restart phone and check logs

## Summary

The system now works **completely automatically** and **offline**:

1. **One-time setup** (with internet): Download payment schedule
2. **Automatic checking** (no internet): Check dates every hour
3. **Automatic locking** (no internet): Lock when payment overdue
4. **Customer does nothing**: Everything happens in background

Perfect for customers who cannot afford mobile data!
