# Quick Setup Guide - Automatic Offline Lock System

## What You Get

✅ Phone **automatically locks** when payment is late  
✅ Works **completely offline** (no internet needed)  
✅ Customer does **nothing** - all automatic  
✅ Payment schedule downloaded **once** during setup  
✅ Checks payment dates **every hour** in background  

## Setup Steps (5 Minutes)

### Step 1: Prepare Phone (In Your Shop)

1. **Install App**
   ```bash
   # Build and install
   ./gradlew installDebug
   ```

2. **Set as Device Owner** (Phone must be factory reset first)
   ```bash
   adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver
   ```
   
   ✅ Success message: "Success: Device owner set to..."

3. **Start Backend Server** (On your computer)
   ```bash
   cd Backend/src/API
   dotnet run
   ```
   
   ✅ Server running on: http://localhost:5000

### Step 2: Configure API URL

**If using Android Emulator:**
- Already configured: `http://10.0.2.2:5000`
- No changes needed!

**If using Physical Phone:**
1. Find your computer's IP address:
   ```bash
   # Windows
   ipconfig
   
   # Mac/Linux
   ifconfig
   ```
   
2. Update `ApiClient.kt`:
   ```kotlin
   private const val BASE_URL = "http://YOUR_IP:5000"
   // Example: "http://192.168.1.100:5000"
   ```

3. Rebuild app:
   ```bash
   ./gradlew installDebug
   ```

### Step 3: Enroll Customer (Requires Internet - ONE TIME)

1. **Open App** on phone
   - Shows enrollment screen

2. **Enable Demo Mode** (for testing without Device Owner)
   - Tap status text 7 times
   - Tap "Enable Demo Mode" button

3. **Tap "Enroll Device"**
   - Registers with backend
   - **Downloads payment schedule**
   - **Saves to local file**
   - Starts automatic checking

4. **Success!**
   - Shows "Enrollment successful"
   - "Payment schedule downloaded"
   - "Automatic payment checking enabled"

### Step 4: Give Phone to Customer

✅ **Done!** Phone now works automatically:
- Checks payment dates every hour
- Locks when payment overdue
- No internet required
- No customer action needed

## How to Test

### Test 1: Verify Payment Schedule Downloaded

```bash
# Check if file exists
adb shell ls /data/data/com.example.lockp/files/.payment_schedule

# View contents
adb shell cat /data/data/com.example.lockp/files/.payment_schedule
```

✅ Should show JSON with payment dates

### Test 2: Verify Auto-Lock Service Running

```bash
# Check logs
adb logcat | grep AutoLockService
```

✅ Should see: "Auto lock service started - checking payment status"

### Test 3: Simulate Overdue Payment

**Option A: Edit Schedule File (Advanced)**
```bash
# Pull file
adb pull /data/data/com.example.lockp/files/.payment_schedule

# Edit: Change next payment dueDate to yesterday
# Example: "dueDate": "2026-01-14"

# Push back
adb push .payment_schedule /data/data/com.example.lockp/files/
```

**Option B: Wait for Real Due Date**
- Just wait until actual payment due date passes
- Phone will lock automatically

**Option C: Trigger Manual Check**
```bash
# Force immediate check
adb shell am startservice com.example.lockp/.service.AutoLockService
```

✅ Phone should lock with payment message

### Test 4: Verify Offline Operation

1. Enroll phone (with internet)
2. **Turn off WiFi and mobile data**
3. Wait 1 hour OR restart phone
4. Check logs - should still check payment dates
5. ✅ Works completely offline!

## Daily Operation

### When Customer Makes Payment

**If Customer Has Internet:**
1. Customer pays
2. You mark payment in admin panel
3. Phone checks in automatically
4. Phone unlocks automatically

**If Customer Has NO Internet:**
1. Customer pays at your shop
2. You mark payment in admin panel
3. You send unlock command
4. Customer connects to WiFi (at home/shop)
5. Phone unlocks

**Emergency (Customer at Shop):**
1. Customer brings phone
2. Connect to shop WiFi
3. Send unlock command
4. Phone unlocks immediately

## Monitoring

### Check Service Status
```bash
adb logcat | grep -E "AutoLockService|PaymentScheduleManager"
```

### Expected Logs

**Every Hour:**
```
AutoLockService: Auto lock service started
PaymentScheduleManager: Payment check OK - 10 days until next payment
AutoLockService: Next auto-check scheduled in 1 hour
```

**When Overdue:**
```
PaymentScheduleManager: Payment #2 is overdue
AutoLockService: PAYMENT OVERDUE - LOCKING DEVICE
LockController: Locking device: Payment #2 overdue...
```

## Troubleshooting

### Problem: Enrollment Fails

**Error: "Value <html> cannot be converted to JSONObject"**
- Backend not running
- Wrong API URL
- No internet connection

**Solution:**
1. Start backend: `cd Backend/src/API && dotnet run`
2. Check API URL in ApiClient.kt
3. Verify phone has internet

### Problem: Payment Schedule Not Downloaded

**Check:**
```bash
adb shell ls /data/data/com.example.lockp/files/.payment_schedule
```

**If missing:**
1. Re-enroll device
2. Check backend has payment data
3. Check enrollment logs

### Problem: Phone Not Locking

**Check service:**
```bash
adb logcat | grep AutoLockService
```

**If not running:**
```bash
# Start manually
adb shell am startservice com.example.lockp/.service.AutoLockService
```

**If still not working:**
1. Check payment schedule exists
2. Verify payment is actually overdue
3. Check Device Owner status
4. Restart phone

### Problem: "Not Device Owner" Error

**Solution:**
1. Factory reset phone
2. Do NOT add any Google accounts
3. Install app
4. Run: `adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver`
5. Then enroll

## Important Notes

### Internet Requirements

**Required (ONE TIME ONLY):**
- ✅ Initial enrollment
- ✅ Download payment schedule

**Optional (For Convenience):**
- ⚪ Automatic unlock after payment
- ⚪ Sync payment status
- ⚪ Remote commands

**NEVER Required:**
- ❌ Payment date checking
- ❌ Automatic locking
- ❌ Daily operation

### Customer Cannot Bypass

Customer CANNOT:
- ❌ Turn off the service
- ❌ Delete payment schedule
- ❌ Uninstall app
- ❌ Clear app data
- ❌ Disable auto-lock
- ❌ Bypass lock screen

All protected by Device Owner!

## Backend Setup

### Create Payment Plan (Admin Panel)

1. Go to: http://localhost:5000/Admin
2. Click "Customers" → "Create Customer"
3. Fill customer details
4. Click "Create Payment Plan"
5. Enter:
   - Phone model
   - Phone price
   - Down payment
   - Number of installments
6. Save

Payment schedule automatically created!

### View Device Status

1. Go to: http://localhost:5000/Admin/Devices
2. See all enrolled devices
3. View payment status
4. Send lock/unlock commands

## Summary

**Setup Once:**
1. Install app + set Device Owner (5 min)
2. Start backend server (1 min)
3. Enroll customer (2 min)

**Works Forever:**
- ✅ Automatic payment checking
- ✅ Automatic locking when overdue
- ✅ No internet required
- ✅ No customer action needed
- ✅ Cannot be bypassed

**Perfect for customers without mobile data!**
