# Backend Connection Guide

## Error: "Enrollment failed: Value <html> of type java.lang.String cannot be converted to JSONObject"

This error means the Android app is receiving HTML instead of JSON from the backend, which typically indicates:
1. The backend server is not running
2. The API URL is incorrect
3. The backend is returning an error page

## Solution Steps

### Step 1: Configure the Backend URL

The API URL is configured in `app/src/main/java/com/example/lockp/api/ApiClient.kt`

#### For Android Emulator:
```kotlin
private const val BASE_URL = "http://10.0.2.2:5000"
```
- `10.0.2.2` is a special IP that maps to `localhost` on your computer from the emulator

#### For Physical Android Device:
```kotlin
private const val BASE_URL = "http://YOUR_COMPUTER_IP:5000"
```
- Replace `YOUR_COMPUTER_IP` with your computer's local IP address
- Find your IP:
  - Windows: `ipconfig` (look for IPv4 Address)
  - Mac/Linux: `ifconfig` or `ip addr`
- Example: `http://192.168.1.100:5000`

#### For Production:
```kotlin
private const val BASE_URL = "https://your-production-server.com"
```

### Step 2: Start the Backend Server

Navigate to the Backend directory and start the API:

```bash
cd Backend/src/API
dotnet run
```

The server should start on `http://localhost:5000` (or `https://localhost:5001`)

You should see output like:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[0]
      Application started.
```

### Step 3: Verify Backend is Running

Test the backend with curl or a browser:

```bash
# Test if server is responding
curl http://localhost:5000/api/devices/register -X POST -H "Content-Type: application/json" -d "{}"
```

You should get a JSON response (even if it's an error), not HTML.

### Step 4: Check Firewall Settings

If using a physical device, ensure:
1. Your computer's firewall allows incoming connections on port 5000
2. Both devices are on the same network
3. The backend is listening on all interfaces (not just localhost)

To make the backend listen on all interfaces, update `Backend/src/API/Program.cs`:

```csharp
builder.WebHost.UseUrls("http://0.0.0.0:5000");
```

### Step 5: Update Android Network Security

For HTTP connections (non-HTTPS), you need to allow cleartext traffic.

Create/update `app/src/main/res/xml/network_security_config.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <domain-config cleartextTrafficPermitted="true">
        <domain includeSubdomains="true">10.0.2.2</domain>
        <domain includeSubdomains="true">192.168.1.100</domain>
        <!-- Add your computer's IP here -->
    </domain-config>
</network-security-config>
```

Then reference it in `AndroidManifest.xml`:

```xml
<application
    android:networkSecurityConfig="@xml/network_security_config"
    ...>
```

### Step 6: Test the Connection

1. Start the backend server
2. Launch the Android app
3. Enable demo mode (tap status 7 times)
4. Tap "Enable Demo Mode"
5. Tap "Enroll Device"
6. Check logcat for connection details:
   ```
   adb logcat | grep ApiClient
   ```

## Common Issues

### Issue: "Connection refused"
- Backend is not running
- Wrong port number
- Firewall blocking connection

### Issue: "Network unreachable"
- Device not on same network as computer
- Wrong IP address
- VPN interfering with connection

### Issue: "Cleartext HTTP traffic not permitted"
- Need to add network security config (see Step 5)

### Issue: "SSL handshake failed"
- Using HTTPS with self-signed certificate
- Use HTTP for development or add certificate to Android

## Quick Test Setup

For fastest testing:

1. **Use Android Emulator** (not physical device)
2. **Set BASE_URL to** `http://10.0.2.2:5000`
3. **Start backend:** `cd Backend/src/API && dotnet run`
4. **Run app** and enroll in demo mode

## Debugging Tips

### Check Backend Logs
Watch the backend console for incoming requests:
```
info: Microsoft.AspNetCore.Hosting.Diagnostics[1]
      Request starting HTTP/1.1 POST http://localhost:5000/api/devices/register
```

### Check Android Logs
```bash
adb logcat | grep -E "ApiClient|EnrollmentActivity"
```

Look for:
- `POST http://10.0.2.2:5000/api/devices/register`
- `Response code: 200`
- `Response: {"deviceId":"...","token":"..."}`

### Test Backend Directly
```bash
curl -X POST http://localhost:5000/api/devices/register \
  -H "Content-Type: application/json" \
  -d '{
    "imei": "123456789",
    "androidId": "test123",
    "model": "Test Device",
    "manufacturer": "Test",
    "osVersion": "13",
    "appVersion": "1.0.0"
  }'
```

Expected response:
```json
{
  "deviceId": "some-guid",
  "token": "some-jwt-token"
}
```

## Alternative: Mock Backend for Testing

If you can't run the backend, you can temporarily mock the response in the app for UI testing only.
