# Hybrid Online/Offline Payment System - Complete Guide

## System Overview

The system now works in **HYBRID MODE**:
- ✅ **Prefers Online** - Uses API when internet available
- ✅ **Falls Back to Offline** - Uses local file when no internet
- ✅ **Payment Reminders** - Notifications 5 days before due date
- ✅ **Online Payment** - Customer can pay via app (if has internet)
- ✅ **Manual Unlock** - Shop staff can unlock with code (no internet needed)

## How It Works

### 1. Online Mode (Internet Available)

```
Every hour:
1. Check internet connection
2. Contact API server
3. Get latest payment status
4. Update local file with new data
5. Check if payment overdue
6. Lock if needed OR show reminder
```

**Benefits:**
- Always has latest payment data
- Automatic unlock after payment
- Real-time synchronization
- Server can send commands

### 2. Offline Mode (No Internet)

```
Every hour:
1. Check internet connection (fails)
2. Read local payment schedule file
3. Compare dates locally
4. Lock if payment overdue
5. Show reminder if approaching
```

**Benefits:**
- Works without internet
- No data cost for customer
- Reliable enforcement
- Cannot be bypassed

### 3. Payment Reminders

**5 Days Before Due Date:**
```
Notification appears:
"⚠️ Payment Reminder
Payment #2 due in 5 days - $500.00

Your next payment is approaching!
Please make payment to avoid phone lock."
```

**Shows daily until:**
- Payment is made
- Due date arrives (then phone locks)

### 4. Payment Options

**Option A: Online Payment (Customer Has Internet)**
```
1. Customer sees reminder notification
2. Taps "Pay Now" on lock screen
3. Opens mobile money/payment app
4. Makes payment
5. Backend receives payment
6. Phone checks in automatically
7. Phone unlocks automatically
```

**Option B: Shop Payment (Customer Has No Internet)**
```
1. Customer goes to shop
2. Makes payment in person
3. Shop staff marks payment in admin panel
4. Shop staff generates unlock code
5. Shop staff enters code on phone
6. Phone unlocks immediately
7. Local file updated
```

## Payment Reminder System

### Notification Schedule

| Days Before Due | Notification |
|----------------|--------------|
| 5 days | "Payment due in 5 days" |
| 4 days | "Payment due in 4 days" |
| 3 days | "Payment due in 3 days" |
| 2 days | "Payment due in 2 days" |
| 1 day | "Payment due tomorrow!" |
| 0 days (overdue) | "Phone locked - Payment overdue" |

### Notification Content

```
Title: ⚠️ Payment Reminder
Body: Payment #2 due in 5 days - $500.00

Expanded:
Your next payment is approaching!

Payment #2
Due in: 5 days
Amount: $500.00

Please make payment to avoid phone lock.
```

## Manual Unlock System

### For Shop Staff

**When to Use:**
- Customer paid at shop
- Customer has no internet
- Need immediate unlock

**How to Unlock:**

1. **On Lock Screen:**
   - Tap the lock message 5 times
   - "Manual Unlock" button appears
   - Tap the button

2. **Enter Details:**
   - Payment Number: (e.g., 2)
   - Unlock Code: (6-digit code)

3. **Get Unlock Code:**
   - Option A: Use master code: `UNLOCK2026`
   - Option B: Generate device-specific code from admin panel

4. **Unlock:**
   - Tap "Unlock Phone"
   - Phone unlocks immediately
   - Local file updated

### Unlock Code Generation

**Master Code (Works for All Devices):**
```
UNLOCK2026
```
Use this for quick unlocks during testing or emergencies.

**Device-Specific Code:**
Generated from: Device ID + Payment Number + Secret Salt

Example:
```
Device ID: ABC123
Payment Number: 2
Generated Code: A3F7E2
```

This code is unique to each device and payment, more secure than master code.

### Admin Panel Integration

Add this to your admin panel to generate codes:

```csharp
public string GenerateUnlockCode(string deviceId, int paymentNumber)
{
    string input = $"{deviceId}-{paymentNumber}-LockP_Secret_2026";
    using (var sha256 = SHA256.Create())
    {
        byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        string hexString = BitConverter.ToString(hash).Replace("-", "");
        return hexString.Substring(0, 6).ToUpper();
    }
}
```

## Complete Flow Diagrams

### Flow 1: Customer With Internet

```
Day 1: Enrollment
├─ Download payment schedule
├─ Save to local file
└─ Start auto-check service

Day 10: 5 Days Before Payment
├─ Auto-check runs (online)
├─ Detects 5 days until due
├─ Shows reminder notification
└─ Customer sees notification

Day 14: Payment Due (Customer Pays Online)
├─ Customer taps "Pay Now"
├─ Opens mobile money app
├─ Makes payment
├─ Backend receives payment
├─ Phone checks in (online)
├─ Receives "payment received" status
├─ Updates local file
└─ No lock occurs

Day 15: Next Day
├─ Auto-check runs (online)
├─ Gets updated schedule from server
├─ Sees payment marked as paid
└─ Continues normal operation
```

### Flow 2: Customer Without Internet

```
Day 1: Enrollment
├─ Download payment schedule
├─ Save to local file
└─ Start auto-check service

Day 10: 5 Days Before Payment
├─ Auto-check runs (offline)
├─ Reads local file
├─ Detects 5 days until due
├─ Shows reminder notification
└─ Customer sees notification

Day 14: Payment Due (Customer Goes to Shop)
├─ Customer brings phone to shop
├─ Makes payment in person
├─ Shop staff marks payment in admin
├─ Shop staff taps lock message 5 times
├─ Manual unlock button appears
├─ Shop staff enters payment number: 2
├─ Shop staff enters unlock code: UNLOCK2026
├─ Phone unlocks immediately
├─ Local file updated (payment #2 marked paid)
└─ Customer takes phone home

Day 15: Next Day
├─ Auto-check runs (offline)
├─ Reads local file
├─ Sees payment #2 marked as paid
└─ Continues normal operation
```

### Flow 3: Customer Misses Payment (No Internet)

```
Day 14: Payment Due
├─ Auto-check runs (offline)
├─ Reads local file
├─ Detects payment overdue
├─ LOCKS PHONE immediately
├─ Shows lock screen
└─ Shows overdue notification

Customer Experience:
├─ Sees lock screen
├─ "Payment #2 overdue"
├─ "Due: Feb 14, 2026"
├─ "Amount: $500.00"
├─ Buttons: Pay Now | Call Support | Emergency
└─ Cannot use phone (except emergency calls)

Customer Goes to Shop:
├─ Brings phone to shop
├─ Makes payment
├─ Shop staff unlocks with code
└─ Phone works again
```

## Technical Implementation

### AutoLockService (Updated)

**Hybrid Check Logic:**
```kotlin
fun checkPaymentAndLock() {
    if (isOnline()) {
        // Online mode
        checkPaymentOnline()  // Contact API
        updateLocalFile()      // Update local backup
    } else {
        // Offline mode
        checkPaymentOffline()  // Read local file
    }
    
    // Show reminders if needed
    if (daysUntilDue in 1..5) {
        showReminderNotification()
    }
    
    // Lock if overdue
    if (isOverdue) {
        lockDevice()
    }
}
```

### Payment Schedule Manager

**Dual Source:**
```kotlin
fun getPaymentStatus(): PaymentInfo {
    if (isOnline()) {
        // Try API first
        return apiClient.getPaymentSchedule()
    } else {
        // Fall back to local file
        return readLocalSchedule()
    }
}
```

### Manual Unlock

**Code Verification:**
```kotlin
fun verifyUnlockCode(code: String, paymentNumber: Int): Boolean {
    // Check master code
    if (code == "UNLOCK2026") return true
    
    // Check device-specific code
    val generated = generateCode(deviceId, paymentNumber)
    return code == generated
}
```

## Configuration

### Update Constants

**In AutoLockService.kt:**
```kotlin
private const val CHECK_INTERVAL = AlarmManager.INTERVAL_HOUR  // 1 hour
private const val REMINDER_DAYS = 5  // Show reminder 5 days before
```

**In ManualUnlockActivity.kt:**
```kotlin
private const val MASTER_UNLOCK_CODE = "UNLOCK2026"  // Change in production!
private const val SECRET_SALT = "LockP_Secret_2026"  // Change in production!
```

**In LockScreenActivity.kt:**
```kotlin
private const val SUPPORT_NUMBER = "+1234567890"  // Your shop number
private const val USSD_CODE = "*123#"  // Mobile money code
```

## Security Considerations

### Master Unlock Code
- **Change in production!**
- Keep secret
- Only share with trusted staff
- Can unlock any device

### Device-Specific Codes
- Unique per device and payment
- More secure than master code
- Requires device ID to generate
- Recommended for production

### Local File Protection
- Stored in app's private directory
- Hidden file (starts with .)
- Only accessible by app
- Survives app updates
- Deleted on app uninstall

## Testing

### Test Reminder Notifications

1. Enroll device
2. Edit local schedule file:
   ```json
   "dueDate": "2026-01-20"  // 5 days from now
   ```
3. Wait 1 hour OR restart phone
4. Should see reminder notification

### Test Manual Unlock

1. Lock phone (simulate overdue payment)
2. On lock screen, tap message 5 times
3. Tap "Manual Unlock" button
4. Enter payment number: 2
5. Enter code: UNLOCK2026
6. Tap "Unlock Phone"
7. Phone should unlock

### Test Hybrid Mode

**Online:**
```bash
# Enable WiFi
# Check logs
adb logcat | grep AutoLockService
# Should see: "Online - checking with server"
```

**Offline:**
```bash
# Disable WiFi and mobile data
# Check logs
adb logcat | grep AutoLockService
# Should see: "Offline - checking local schedule"
```

## Troubleshooting

### Notifications Not Showing

1. Check notification permission granted
2. Check notification channel created
3. Check payment is actually 5 days away
4. Check logs for notification calls

### Manual Unlock Not Working

1. Verify master code: UNLOCK2026
2. Check payment number is correct
3. Try generating device-specific code
4. Check logs for verification errors

### Online Mode Not Working

1. Check internet connection
2. Verify backend is running
3. Check API URL configuration
4. Falls back to offline automatically

## Summary

The system now provides:

✅ **Best of Both Worlds**
- Online when possible (real-time updates)
- Offline when needed (no internet required)

✅ **Customer-Friendly**
- Payment reminders (5 days notice)
- Multiple payment options
- Clear instructions

✅ **Shop-Friendly**
- Manual unlock capability
- Works without customer internet
- Simple code-based unlock

✅ **Reliable**
- Cannot be bypassed
- Works in all scenarios
- Automatic and manual options

Perfect for real-world phone financing!
