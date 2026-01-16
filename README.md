# Phone Financing Lock System

A production-ready Android device financing system using Android Enterprise Device Owner capabilities and ASP.NET Core backend.

## Overview

This system enables legitimate device financing by allowing controlled device locking when payments are overdue, while maintaining emergency access and full reversibility.

## Features

### Android Application (Kotlin)
- ✅ Device Owner implementation (Android Enterprise)
- ✅ Secure device enrollment
- ✅ Automatic lock/unlock based on payment status
- ✅ Persistent lock state (survives reboot)
- ✅ Factory reset protection
- ✅ Emergency call access always available
- ✅ Periodic server check-in
- ✅ Command signature verification
- ✅ Root and tamper detection
- ✅ Encrypted local storage

### Backend System (ASP.NET Core)
- ✅ Clean Architecture with CQRS
- ✅ JWT authentication
- ✅ Device management
- ✅ Payment plan tracking
- ✅ Automatic lock/unlock commands
- ✅ Command signing and verification
- ✅ Audit logging
- ✅ PostgreSQL/MySQL support
- ✅ RESTful API

## Architecture

```
┌─────────────────┐         ┌──────────────────┐
│  Android Device │◄────────┤  ASP.NET Core    │
│  (Device Owner) │  HTTPS  │  Web API         │
│                 ├────────►│                  │
│  - Lock Control │         │  - Commands      │
│  - Check-in     │         │  - Payments      │
│  - Enrollment   │         │  - Device Mgmt   │
└─────────────────┘         └──────────────────┘
                                     │
                                     ▼
                            ┌──────────────────┐
                            │  PostgreSQL DB   │
                            │                  │
                            │  - Devices       │
                            │  - Payments      │
                            │  - Commands      │
                            └──────────────────┘
```

## Project Structure

```
.
├── app/                          # Android Application (Kotlin)
│   └── src/main/java/com/example/lockp/
│       ├── admin/                # Device Owner components
│       ├── controller/           # Lock & Policy controllers
│       ├── service/              # Background services
│       ├── api/                  # API client
│       ├── storage/              # Secure storage
│       ├── security/             # Security validation
│       └── ui/                   # User interface
│
├── Backend/                      # ASP.NET Core Backend
│   └── src/
│       ├── Domain/               # Domain entities
│       ├── Application/          # Business logic (CQRS)
│       ├── Infrastructure/       # Data access & services
│       └── API/                  # Web API controllers
│
├── DEPLOYMENT_GUIDE.md           # Deployment instructions
├── SECURITY_CHECKLIST.md         # Security requirements
├── API_DOCUMENTATION.md          # API reference
└── README.md                     # This file
```

## Quick Start

### Prerequisites
- Android Studio
- .NET 7.0 SDK
- PostgreSQL 13+
- Physical Android device (Android 10+)

### 1. Setup Backend

```bash
cd Backend/src/API

# Update connection string in appsettings.json
# Update JWT secret key

# Run migrations
dotnet ef database update

# Run API
dotnet run
```

### 2. Setup Android App

```bash
# Update API URL in ApiClient.kt
# Update server public key in SecurityValidator.kt

# Build APK
./gradlew assembleRelease

# Install on device
adb install app/build/outputs/apk/release/app-release.apk

# Set as Device Owner
adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver
```

### 3. Test Flow

1. Open app and enroll device
2. Create payment plan via API
3. Mark payment as overdue
4. Device will lock on next check-in
5. Confirm payment via API
6. Device will unlock on next check-in

## Payment Flow

```
1. Customer purchases device with payment plan
   ↓
2. Device enrolled as Device Owner
   ↓
3. Device checks in every 15 minutes
   ↓
4. Backend checks payment status
   ↓
5a. Payment overdue → Send LOCK command
5b. Payment received → Send UNLOCK command
   ↓
6. Device executes command
   ↓
7. Device confirms execution
```

## Lock Behavior

### When Locked:
- ✅ Phone app accessible (calls)
- ✅ SMS app accessible
- ✅ Emergency calls always work
- ✅ Payment app accessible
- ✅ Lock screen shows payment info
- ❌ Other apps hidden
- ❌ Cannot factory reset
- ❌ Cannot uninstall lock app

### When Unlocked:
- ✅ All apps accessible
- ✅ Normal device operation
- ✅ Can install/uninstall apps
- ✅ Full device functionality

## Security Features

- **Command Signing**: All commands digitally signed
- **Replay Protection**: One-time use commands with expiration
- **Root Detection**: Detects rooted devices
- **Tamper Detection**: Detects time manipulation and debugging
- **Encrypted Storage**: Sensitive data encrypted locally
- **JWT Authentication**: Secure device authentication
- **HTTPS Only**: All communication encrypted
- **Factory Reset Protection**: Lock survives factory reset

## Legal & Compliance

⚠️ **IMPORTANT**: This system must be used legally and ethically:

- ✅ Customer must sign agreement before activation
- ✅ Terms must clearly explain lock mechanism
- ✅ Grace period required before locking
- ✅ Emergency access always available
- ✅ Immediate unlock after payment
- ✅ Customer support available
- ✅ Dispute resolution process
- ❌ Never encrypt user files
- ❌ Never delete user data
- ❌ Never block emergency calls

## API Endpoints

- `POST /api/devices/register` - Register device
- `POST /api/devices/checkin` - Check-in and get commands
- `POST /api/devices/command/confirm` - Confirm command execution
- `POST /api/payments/confirm` - Confirm payment received
- `POST /api/devices/{id}/unlock` - Manual unlock (admin)
- `GET /api/devices/{id}/status` - Get device status

See [API_DOCUMENTATION.md](API_DOCUMENTATION.md) for details.

## Configuration

### Android App (Kotlin)
- `ApiClient.kt`: Update BASE_URL
- `SecurityValidator.kt`: Update SERVER_PUBLIC_KEY
- `CheckInService.kt`: Adjust check-in interval

### Backend
- `appsettings.json`: Database connection, JWT settings
- `CommandService.cs`: Grace period, lock logic
- `Program.cs`: CORS, authentication

## Monitoring

Monitor these metrics:
- Device check-in frequency
- Command execution success rate
- Payment confirmation latency
- Lock/unlock event counts
- API error rates

## Troubleshooting

### Device won't lock
- Check device owner status
- Verify API connectivity
- Check command signature
- Review device logs

### Device won't unlock
- Verify payment confirmed in database
- Check pending commands
- Force check-in from device
- Use manual unlock API

### Device Owner not working
- Must be set during factory setup or via ADB
- Cannot have Google account added first
- Check with: `adb shell dpm list-owners`

## Production Checklist

- [ ] Change all default keys and secrets
- [ ] Enable HTTPS with valid SSL certificate
- [ ] Set up database backups
- [ ] Configure monitoring and alerting
- [ ] Test emergency call functionality
- [ ] Legal review of customer agreements
- [ ] Security audit completed
- [ ] Load testing completed
- [ ] Customer support trained

## License

This is a commercial system for legitimate device financing. Use responsibly and legally.

## Support

For issues or questions:
1. Check logs: `adb logcat | grep LockP`
2. Review API logs
3. Consult documentation
4. Contact support team

## Disclaimer

This system is designed for legitimate device financing operations. It must be used in compliance with all applicable laws and regulations. The developers are not responsible for misuse of this system.
