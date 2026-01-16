# Splash Screen and Navigation Implementation

## Overview

The app now has a proper splash screen and navigation flow that routes users to the appropriate screen based on device state.

## App Flow

```
┌─────────────────┐
│  MainActivity   │  (Splash Screen - 2 seconds)
│  (Launcher)     │
└────────┬────────┘
         │
         ├─── Device Locked? ──────────► LockScreenActivity
         │
         ├─── Not Registered? ─────────► EnrollmentActivity
         │                                      │
         │                                      ▼
         └─── Registered & Unlocked ───► DashboardActivity
```

## New/Updated Files

### 1. MainActivity.kt (Updated)
- **Purpose**: Splash screen and router
- **Duration**: 2 second splash
- **Logic**: 
  - Checks if device is locked → LockScreenActivity
  - Checks if device is registered → EnrollmentActivity
  - Otherwise → DashboardActivity

### 2. activity_splash.xml (New)
- **Layout**: Splash screen with logo, app name, tagline, and loading indicator
- **Design**: Dark theme with centered content
- **Elements**:
  - App logo (120dp)
  - App name (32sp, bold)
  - Tagline "Secure Device Financing"
  - Progress bar
  - Version info at bottom

### 3. DashboardActivity.kt (New)
- **Purpose**: Main screen when device is enrolled and unlocked
- **Features**:
  - Shows device status (Active/Locked/Not Device Owner)
  - Displays device ID
  - Shows last check-in time
  - Manual check-in button
  - Refresh status button
  - Auto-redirects to lock screen if device gets locked

### 4. activity_dashboard.xml (New)
- **Layout**: Dashboard with status card and action buttons
- **Elements**:
  - Device status display
  - Device ID
  - Last check-in timestamp
  - Check-in button
  - Refresh button
  - Info text about automatic check-ins

### 5. Updated Resources

#### colors.xml
```xml
<color name="splash_background">#1a1a1a</color>
<color name="splash_text">#FFFFFF</color>
<color name="splash_text_secondary">#CCCCCC</color>
<color name="splash_accent">#4CAF50</color>
```

#### strings.xml
```xml
<string name="app_name">LockP</string>
<string name="splash_tagline">Secure Device Financing</string>
<string name="version_info">Version 1.0.0</string>
```

#### themes.xml
```xml
<style name="SplashTheme" parent="android:Theme.Material.Light.NoActionBar">
    <item name="android:windowBackground">@color/splash_background</item>
    <item name="android:statusBarColor">@color/splash_background</item>
    <item name="android:navigationBarColor">@color/splash_background</item>
    <item name="android:windowFullscreen">true</item>
</style>
```

### 6. AndroidManifest.xml (Updated)
- MainActivity set as launcher activity with SplashTheme
- DashboardActivity added
- EnrollmentActivity no longer launcher

## Navigation Paths

### Path 1: First Time Setup
```
MainActivity (Splash)
    ↓
EnrollmentActivity (Not registered)
    ↓ (After enrollment)
DashboardActivity
```

### Path 2: Normal Operation
```
MainActivity (Splash)
    ↓
DashboardActivity (Registered & Unlocked)
```

### Path 3: Payment Overdue
```
MainActivity (Splash)
    ↓
LockScreenActivity (Device locked)
    ↓ (After payment)
DashboardActivity
```

### Path 4: Device Owner Lost
```
MainActivity (Splash)
    ↓
EnrollmentActivity (Not device owner)
```

## Key Features

### Splash Screen
- ✅ 2-second display duration
- ✅ Dark theme with branding
- ✅ Loading indicator
- ✅ Version information
- ✅ Fullscreen mode
- ✅ Custom theme

### Dashboard
- ✅ Real-time status display
- ✅ Device ID visibility
- ✅ Last check-in tracking
- ✅ Manual check-in trigger
- ✅ Status refresh
- ✅ Auto-redirect on lock
- ✅ Clean, card-based UI

### Navigation Logic
- ✅ Smart routing based on state
- ✅ Prevents back navigation to splash
- ✅ Handles all device states
- ✅ Seamless transitions

## Testing Checklist

- [ ] Splash screen displays for 2 seconds
- [ ] First launch routes to enrollment
- [ ] After enrollment routes to dashboard
- [ ] Dashboard shows correct device info
- [ ] Manual check-in works
- [ ] Refresh updates status
- [ ] Lock state redirects to lock screen
- [ ] Unlock state returns to dashboard
- [ ] Back button doesn't return to splash

## Customization Options

### Change Splash Duration
In `MainActivity.kt`:
```kotlin
companion object {
    private const val SPLASH_DURATION = 2000L // Change to desired milliseconds
}
```

### Change Splash Colors
In `colors.xml`:
```xml
<color name="splash_background">#YourColor</color>
<color name="splash_accent">#YourAccentColor</color>
```

### Change App Name/Tagline
In `strings.xml`:
```xml
<string name="app_name">Your App Name</string>
<string name="splash_tagline">Your Tagline</string>
```

### Add Custom Logo
Replace `ic_launcher_foreground` in drawable folders with your logo.

## Notes

- Splash screen uses Handler with postDelayed for timing
- All activities call `finish()` after navigation to prevent back stack issues
- Dashboard checks lock state in `onResume()` for real-time updates
- Manual check-in disables button for 3 seconds to prevent spam
- Version info can be dynamically loaded from BuildConfig if needed
