# Phone Financing Lock System - Deployment Guide

## Prerequisites

### Android App
- Android Studio Arctic Fox or later
- Android SDK 29+ (Android 10+)
- Kotlin 1.8+
- Physical device for testing (Device Owner cannot be tested on emulator with Google Play)

### Backend
- .NET 7.0 SDK or later
- PostgreSQL 13+ or MySQL 8+
- SSL certificate for production

## Android App Deployment

### 1. Device Owner Provisioning

#### Method 1: ADB Provisioning (Development/Testing)
```bash
# Factory reset device first
# Skip Google account setup
# Enable USB debugging

# Install APK
adb install app-release.apk

# Set as device owner
adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver
```

#### Method 2: QR Code Provisioning (Production)
1. Generate provisioning QR code with:
```json
{
  "android.app.extra.PROVISIONING_DEVICE_ADMIN_COMPONENT_NAME": "com.example.lockp/.admin.DeviceOwnerReceiver",
  "android.app.extra.PROVISIONING_DEVICE_ADMIN_PACKAGE_DOWNLOAD_LOCATION": "https://yourserver.com/app.apk",
  "android.app.extra.PROVISIONING_WIFI_SSID": "YourWiFi",
  "android.app.extra.PROVISIONING_WIFI_PASSWORD": "password"
}
```

2. During factory setup:
   - Tap screen 6 times on welcome screen
   - Scan QR code
   - Device will download and provision app

#### Method 3: NFC Provisioning
- Use NFC bump during setup
- Requires NFC-enabled provisioning device

### 2. App Configuration

Update `ApiClient.kt`:
```kotlin
private const val BASE_URL = "https://your-api-server.com"
```

Update `SecurityValidator.kt`:
```kotlin
private const val SERVER_PUBLIC_KEY = "YOUR_ACTUAL_PUBLIC_KEY"
```

### 3. Build Release APK
```bash
cd app
./gradlew assembleRelease

# Sign APK
jarsigner -verbose -sigalg SHA256withRSA -digestalg SHA-256 \
  -keystore your-keystore.jks \
  app/build/outputs/apk/release/app-release-unsigned.apk \
  your-key-alias
```

## Backend Deployment

### 1. Database Setup

```bash
# PostgreSQL
psql -U postgres -d phonefinancing -f Database/schema.sql

# Or use Entity Framework migrations
cd Backend/src/API
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 2. Configuration

Create `appsettings.Production.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=phonefinancing;Username=postgres;Password=yourpassword"
  },
  "Jwt": {
    "SecretKey": "YOUR_SECURE_SECRET_KEY_MIN_32_CHARACTERS_LONG",
    "Issuer": "PhoneFinancingAPI"
  },
  "Security": {
    "SigningKey": "YOUR_COMMAND_SIGNING_KEY"
  }
}
```

### 3. Build and Run

```bash
cd Backend/src/API
dotnet publish -c Release -o ./publish

# Run
dotnet API.dll
```

### 4. Deploy to Server

#### Option 1: Linux with Nginx
```bash
# Install .NET runtime
# Copy publish folder to /var/www/phoneapi

# Create systemd service
sudo nano /etc/systemd/system/phoneapi.service
```

```ini
[Unit]
Description=Phone Financing API

[Service]
WorkingDirectory=/var/www/phoneapi
ExecStart=/usr/bin/dotnet /var/www/phoneapi/API.dll
Restart=always
RestartSec=10
SyslogIdentifier=phoneapi
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
```

```bash
sudo systemctl enable phoneapi
sudo systemctl start phoneapi
```

#### Option 2: Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:7.0
WORKDIR /app
COPY publish/ .
ENTRYPOINT ["dotnet", "API.dll"]
```

```bash
docker build -t phoneapi .
docker run -d -p 5000:80 phoneapi
```

## Security Checklist

- [ ] Change all default keys and secrets
- [ ] Enable HTTPS with valid SSL certificate
- [ ] Configure firewall rules
- [ ] Set up database backups
- [ ] Enable API rate limiting
- [ ] Implement IP whitelisting for admin endpoints
- [ ] Set up monitoring and alerting
- [ ] Configure log rotation
- [ ] Test emergency call functionality
- [ ] Verify factory reset protection works
- [ ] Test lock/unlock flow end-to-end

## Testing

### Test Device Lock Flow
1. Register device
2. Create payment plan
3. Mark payment as overdue
4. Wait for check-in
5. Verify device locks
6. Confirm payment
7. Verify device unlocks

### Test Emergency Access
1. Lock device
2. Verify emergency call works
3. Verify phone app accessible
4. Verify SMS accessible

## Monitoring

Monitor these metrics:
- Device check-in frequency
- Command execution success rate
- Payment confirmation latency
- Lock/unlock event counts
- API error rates

## Support

For issues:
1. Check device logs: `adb logcat | grep LockP`
2. Check API logs
3. Verify network connectivity
4. Confirm device owner status
