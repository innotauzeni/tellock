# Demo Mode Guide

## Overview
Demo mode allows you to test the Phone Financing Lock app without requiring Device Owner privileges. This is useful for development and testing purposes.

## ⚠️ Important Notes
- Demo mode **simulates** lock functionality - it does NOT actually restrict the device
- Lock features will show UI changes but won't enforce real device policies
- This mode is for **testing and development only**
- For production use, you must set the app as Device Owner

## How to Enable Demo Mode

### Step 1: Install and Launch the App
1. Build and install the app on your device
2. Launch the app - you'll see the Enrollment screen

### Step 2: Unlock Developer Mode
1. On the Enrollment screen, you'll see "Device Owner: Not Active" message
2. **Tap the status text 7 times** (the text that says "Device Owner: Not Active...")
3. After 7 taps, you'll see a toast message: "Developer mode unlocked!"
4. An orange "Enable Demo Mode" button will appear

### Step 3: Enable Demo Mode
1. Tap the "Enable Demo Mode" button
2. The screen will update to show "⚠️ DEMO MODE ENABLED ⚠️"
3. The "Enroll Device" button will now be enabled

### Step 4: Enroll Device
1. Tap "Enroll Device"
2. Grant any requested permissions
3. The app will enroll with the backend (requires backend to be running)
4. You'll be taken to the Dashboard

## What Works in Demo Mode

### ✅ Fully Functional
- Device enrollment with backend
- API communication
- Check-in service
- Payment schedule viewing
- UI navigation
- Lock screen display

### ⚠️ Simulated (UI Only)
- Device locking (shows lock screen but doesn't restrict device)
- App disabling (no actual apps are disabled)
- User restrictions (no actual restrictions applied)
- Kiosk mode (not enforced)

## Demo Mode Indicators

When in demo mode, you'll see:
- "⚠️ DEMO MODE ⚠️" banner on enrollment screen
- "⚠️ Demo Mode (No Device Owner)" status on dashboard
- Log messages indicating simulated actions

## Testing Lock Functionality

Even in demo mode, you can test the lock flow:

1. **Trigger a Lock Command** from the backend admin panel
2. The app will receive the command during check-in
3. The lock screen will display (but device won't be restricted)
4. You can still exit the app and use other apps normally
5. **Send an Unlock Command** to test unlock flow

## Switching to Production Mode

To use real Device Owner features:

1. Factory reset the device (or ensure no accounts are added)
2. Install the app
3. Run: `adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver`
4. Launch the app - it will show "Device Owner: Active"
5. Enroll normally (no need for demo mode)

## Troubleshooting

### Demo Mode Button Doesn't Appear
- Make sure you tapped the status text exactly 7 times
- Try restarting the app and tapping again

### Enrollment Fails
- Ensure the backend server is running
- Check the API URL in ApiClient.kt
- Verify network connectivity

### Lock Features Don't Work
- Remember: In demo mode, locks are simulated
- Check logcat for "Demo mode: Simulating..." messages
- For real locking, use Device Owner mode

## Code Changes for Demo Mode

The following components support demo mode:

- **EnrollmentActivity**: Hidden button activation, demo mode flag
- **LockController**: Simulated lock/unlock operations
- **DashboardActivity**: Demo mode indicators in UI
- **PolicyController**: Skips restrictions in demo mode

## Disabling Demo Mode

Demo mode is session-based. To disable:
1. Close the app completely
2. Clear app data (optional)
3. Relaunch the app
4. The app will start fresh without demo mode
