# Offline Mode & Data Sync Guide

## Overview

The LockP app now supports **full offline functionality** with automatic synchronization when internet becomes available. All critical data is stored locally and synced with the backend when online.

## How It Works

### Offline-First Architecture

1. **Local Storage**: All data is saved locally first
2. **Queue System**: Operations are queued when offline
3. **Auto Sync**: Automatic synchronization when internet is detected
4. **Manual Sync**: User can trigger sync manually
5. **Export/Import**: Data can be exported to text files for manual transfer

## Features

### ✅ Works Offline

- Device enrollment (generates temporary ID)
- Check-ins (queued for later sync)
- Command execution (saved locally)
- Payment schedule viewing (from local cache)
- Lock/unlock operations
- All UI navigation

### 🔄 Auto-Syncs When Online

- Pending check-ins
- Command confirmations
- Device registration
- Payment schedule updates

## Using Offline Mode

### 1. Enrollment Without Internet

When you enroll a device without internet:

```
1. Enable Demo Mode (tap status 7 times)
2. Tap "Enable Demo Mode"
3. Tap "Enroll Device"
4. Device gets temporary ID: "OFFLINE_[AndroidID]"
5. All data saved locally
6. When internet available, sync to get real device ID
```

### 2. Check-Ins Offline

Check-ins work normally offline:

```
- App performs check-in locally
- Data queued for sync
- Local commands are used
- When online, queued check-ins sync automatically
```

### 3. Viewing Data Offline

All data is cached locally:

```
- Payment schedules
- Device info
- Command history
- Last sync status
```

## Data Sync Screen

Access from Dashboard → "Data Sync & Offline Mode"

### Features:

**Online Status**
- Shows if device is online or offline
- Real-time connectivity indicator

**Sync Status**
- Last sync time
- Pending data count
- Sync success/failure status

**Actions**
- **Sync Now**: Manually trigger sync (requires internet)
- **Export Data**: Save all data to text file
- **Refresh Status**: Update display

## Local Data Storage

### Storage Location

Data is stored in:
```
/data/data/com.example.lockp/files/local_db/
```

### Files Created:

- `device_info.json` - Device information
- `payment_schedule_[deviceId].json` - Payment schedule
- `command_[commandId].json` - Individual commands
- `pending_checkins.json` - Queued check-ins
- `sync_status.json` - Last sync information

## Export & Import

### Exporting Data

1. Go to Dashboard → "Data Sync & Offline Mode"
2. Tap "Export Data to File"
3. File saved to: `/storage/emulated/0/Android/data/com.example.lockp/files/`
4. Share via any app (email, WhatsApp, etc.)

### Export File Format

```
=== LockP Data Export ===
Export Time: [timestamp]

--- Device Info ---
{
  "androidId": "...",
  "model": "...",
  "manufacturer": "...",
  ...
}

--- Pending Commands (X) ---
{
  "commandId": "...",
  "commandType": "LOCK",
  "status": "pending",
  ...
}

--- Pending Check-ins (X) ---
{
  "deviceId": "...",
  "timestamp": ...,
  "synced": false
}
```

### Use Cases for Export

1. **Manual Backup**: Keep offline backup of device data
2. **Transfer Between Devices**: Move data to another device
3. **Debugging**: Share with support for troubleshooting
4. **Audit Trail**: Keep records of all operations

## Sync Behavior

### Automatic Sync

Sync happens automatically:

- Every check-in (if online)
- When app opens (if online)
- After any API operation
- When connectivity is restored

### Manual Sync

Trigger sync manually:

1. Open Sync screen
2. Tap "Sync Now"
3. View sync results

### Sync Priority

Data syncs in this order:

1. Device registration (if temporary ID)
2. Pending check-ins
3. Command confirmations
4. Fetch latest payment schedule

## Offline Scenarios

### Scenario 1: No Internet During Enrollment

```
User Action: Enroll device
App Behavior:
  ✓ Save device info locally
  ✓ Generate temporary device ID
  ✓ Allow full app usage
  ✓ Queue all operations
  
When Online:
  ✓ Register with backend
  ✓ Get real device ID
  ✓ Sync all queued data
```

### Scenario 2: Internet Lost During Operation

```
User Action: Check-in
App Behavior:
  ✓ Save check-in locally
  ✓ Use local commands
  ✓ Continue normal operation
  ✓ Show offline indicator
  
When Online:
  ✓ Auto-sync queued check-ins
  ✓ Fetch latest commands
  ✓ Update payment schedule
```

### Scenario 3: Extended Offline Period

```
Duration: Days/weeks offline
App Behavior:
  ✓ All operations work locally
  ✓ Data accumulates in queue
  ✓ Export option available
  ✓ Manual transfer possible
  
When Online:
  ✓ Batch sync all data
  ✓ Resolve conflicts
  ✓ Update local cache
```

## Data Cleanup

Old executed commands are automatically cleaned up:

- Default: 7 days after execution
- Keeps storage manageable
- Preserves recent history

## API Changes

### ApiClient Now Supports Offline

All API methods work offline:

```kotlin
// Register device
apiClient.registerDevice(deviceInfo)
// Returns temporary ID if offline

// Check-in
apiClient.checkIn(request)
// Uses local commands if offline

// Get payment schedule
apiClient.getPaymentSchedule(deviceId)
// Returns cached data if offline

// Confirm command
apiClient.confirmCommand(commandId, success, error)
// Queues for sync if offline
```

## Developer Notes

### Testing Offline Mode

1. **Enable Airplane Mode**
   ```
   Settings → Network → Airplane Mode ON
   ```

2. **Use Demo Mode**
   ```
   No backend required
   All operations work locally
   ```

3. **Check Logs**
   ```bash
   adb logcat | grep -E "ApiClient|SyncManager|LocalDatabase"
   ```

### Key Classes

- `LocalDatabase.kt` - Local storage management
- `SyncManager.kt` - Sync orchestration
- `ApiClient.kt` - Offline-aware API calls
- `SyncActivity.kt` - Sync UI

### Storage APIs Used

- `Context.filesDir` - Internal storage
- `JSONObject` - Data serialization
- `File` I/O - Read/write operations

## Troubleshooting

### Data Not Syncing

1. Check internet connection
2. Open Sync screen
3. Tap "Refresh Status"
4. Try "Sync Now"
5. Check logcat for errors

### Export File Not Found

1. Check external storage permission
2. Look in: `/Android/data/com.example.lockp/files/`
3. Try export again

### Temporary Device ID Not Updating

1. Ensure backend is running
2. Check internet connection
3. Open Sync screen
4. Tap "Sync Now"
5. Restart app

## Best Practices

### For Users

1. **Regular Syncs**: Sync when internet available
2. **Export Backups**: Export data periodically
3. **Monitor Status**: Check sync screen regularly
4. **Report Issues**: Export and share data if problems occur

### For Administrators

1. **Backend Monitoring**: Watch for offline devices
2. **Sync Logs**: Monitor sync success rates
3. **Data Validation**: Verify synced data integrity
4. **Conflict Resolution**: Handle duplicate/conflicting data

## Security Considerations

### Local Data Protection

- Stored in app's private directory
- Not accessible to other apps
- Cleared on app uninstall
- Can be encrypted (future enhancement)

### Sync Security

- Uses same authentication as online mode
- Validates data before sync
- Checks signatures on commands
- Prevents replay attacks

## Future Enhancements

Potential improvements:

1. **Encryption**: Encrypt local database
2. **Compression**: Compress export files
3. **Conflict Resolution**: Smart merge of conflicting data
4. **Batch Operations**: Optimize sync performance
5. **Background Sync**: Sync in background service
6. **Peer-to-Peer**: Direct device-to-device sync

## Summary

The offline mode ensures the LockP app works reliably even without internet connectivity. All critical operations are preserved locally and automatically synchronized when connectivity is restored, providing a seamless user experience regardless of network conditions.
