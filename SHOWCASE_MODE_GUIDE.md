# Showcase Mode Guide

## Overview
Showcase Mode is now the **main launcher activity** for the app. When you install and open the app, you'll see the Showcase Mode screen with all demo features available.

## What Changed
1. **MainActivity removed from launcher** - No more crashes on startup
2. **ShowcaseActivity is now the launcher** - Opens directly when app starts
3. **All features accessible in demo mode** - No device owner or enrollment needed
4. **Error handling added** - Better crash prevention

## Features Available in Showcase Mode

### 📱 App Screens
- **Enrollment Screen** - See how device enrollment works
- **Dashboard** - View device status and actions
- **Payment Schedule** - See payment plan with sample data
- **Sync & Offline Mode** - View sync status and offline capabilities

### 🔒 Lock Features
- **Lock Screen** - See what happens when payment is overdue
- **Manual Unlock** - Test unlock code entry (use code: `UNLOCK2026`)

### ⚡ Simulations
- **Payment Reminder** - Trigger a notification for upcoming payment
- **Simulate Lock** - Immediately show lock screen with overdue payment

### 🎬 Demo Controls
- **Exit Showcase** - Clean up demo data and close app

## Sample Data Pre-loaded
- Device ID: `DEMO_DEVICE_001`
- Customer: John Doe (Demo)
- Phone: Samsung Galaxy A14
- Price: $5,000
- Down Payment: $500
- Monthly Payment: $500
- Payment 1: Paid ✅
- Payment 2: Pending (due Mar 15, 2026)
- Payment 3-9: Pending

## How to Use

### 1. Install and Launch
```bash
# Build the APK
./gradlew assembleDebug

# Install on device/emulator
adb install app/build/outputs/apk/debug/app-debug.apk

# Launch app (it will open Showcase Mode automatically)
```

### 2. Navigate Features
- Tap any button to see that feature
- All screens work without backend connection
- All screens work without device owner privileges
- Press back button to return to Showcase Mode

### 3. Demo to Clients
**Suggested Demo Flow:**
1. Start with **Enrollment Screen** - Show how easy setup is
2. Show **Dashboard** - Explain check-in and monitoring
3. Show **Payment Schedule** - Display payment plan
4. **Simulate Reminder** - Show notification 5 days before due date
5. **Simulate Lock** - Show what happens when payment overdue
6. Show **Manual Unlock** - Demonstrate emergency unlock with code
7. Show **Sync Screen** - Explain online/offline capabilities

### 4. Testing Unlock Codes
- Go to Manual Unlock screen
- Enter master code: `UNLOCK2026`
- Or test backend-generated codes (requires backend running)

## Troubleshooting

### App Crashes on Startup
- **Fixed!** MainActivity is no longer the launcher
- ShowcaseActivity has error handling
- If still crashes, check logcat: `adb logcat | grep -i "showcase"`

### Features Not Working
- All features work in demo mode
- No backend connection needed
- No device owner needed
- Sample data is pre-loaded

### Notifications Not Showing
- Grant notification permission when prompted
- Check notification settings for the app
- Notifications work on Android 8.0+

## For Production Use

When ready to deploy for real customers:

1. **Change launcher back to MainActivity**
   - Edit `AndroidManifest.xml`
   - Remove launcher intent from ShowcaseActivity
   - Add launcher intent to MainActivity

2. **Change master unlock code**
   - Edit `ManualUnlockActivity.kt`
   - Change `MASTER_CODE` from `UNLOCK2026` to production code

3. **Update backend URL**
   - Edit `ApiClient.kt`
   - Change `BASE_URL` to production server

4. **Remove demo data**
   - Remove sample payment schedule creation
   - Remove demo device ID

## Next Steps

1. ✅ Test showcase mode on device
2. ✅ Demo all features to clients
3. ⏳ Set up backend server
4. ⏳ Test real enrollment flow
5. ⏳ Test real payment enforcement
6. ⏳ Deploy to production devices
