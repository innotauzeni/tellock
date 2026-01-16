# Complete Phone Financing Lock System Guide

## System Overview

A production-ready phone financing system with:
- **Android App (Kotlin)**: Device Owner app for customers
- **Backend API (ASP.NET Core)**: RESTful API with MySQL
- **Admin Dashboard (Razor Pages)**: Web interface for management

## How It Works

### Customer Journey

1. **Purchase Phone**
   - Customer pays deposit (e.g., $400 on $800 phone)
   - Remaining $400 paid over 9 weeks ($44.44/week)

2. **Device Setup**
   - Phone provisioned as Device Owner during setup
   - Customer enrolls device with backend
   - Payment schedule automatically created

3. **Weekly Payments**
   - Customer sees payment schedule in app
   - Makes weekly payments
   - Admin confirms payments in dashboard

4. **Payment Overdue**
   - If payment not received within grace period (48 hours)
   - Device automatically locks on next check-in
   - Lock screen shows amount due and "PAY NOW" button

5. **Payment Made**
   - Customer makes payment
   - Admin confirms in dashboard
   - Device automatically unlocks

6. **Completion**
   - After 9 weeks, all payments complete
   - Device fully unlocked permanently

## System Components

### 1. Android App (Kotlin)

**Location**: `app/src/main/java/com/example/lockp/`

**Key Features**:
- Device Owner enrollment
- Automatic check-in every 15 minutes
- Payment schedule viewing
- Lock screen with payment info
- Emergency call access always available

**Main Activities**:
- `MainActivity`: Splash screen and router
- `EnrollmentActivity`: Device registration
- `DashboardActivity`: Main screen when unlocked
- `PaymentScheduleActivity`: View payment schedule
- `LockScreenActivity`: Shown when device is locked

**Key Controllers**:
- `LockController`: Manages lock/unlock
- `PolicyController`: App restrictions
- `CheckInService`: Periodic server communication

### 2. Backend API (ASP.NET Core)

**Location**: `Backend/src/`

**Architecture**:
- **Domain**: Entities and business rules
- **Application**: Commands, queries (CQRS)
- **Infrastructure**: Database, services
- **API**: Controllers and Razor Pages

**Key Endpoints**:
```
POST /api/devices/register          - Register device
POST /api/devices/checkin           - Device check-in
GET  /api/paymentschedule/device/{id} - Get payment schedule
POST /api/payments/confirm          - Confirm payment
POST /api/devices/{id}/unlock       - Manual unlock
```

**Admin Pages**:
```
/Admin                    - Dashboard
/Admin/Devices            - Device list
/Admin/Customers/Create   - Create customer & plan
/Admin/Payments           - Confirm payments
```

### 3. Database (MySQL)

**Key Tables**:
- `Customers`: Customer information
- `Devices`: Registered devices
- `PaymentPlans`: Payment plan details
- `Payments`: Weekly payment schedule
- `Commands`: Lock/unlock commands
- `LockEvents`: Audit log

## Setup Guide

### Prerequisites

**Android**:
- Android Studio
- Android SDK 29+
- Physical device (Device Owner requires factory reset)

**Backend**:
- .NET 7.0 SDK
- MySQL 8.0
- Visual Studio or VS Code

### Step 1: Database Setup

```bash
# Create database
mysql -u root -p
CREATE DATABASE phonefinancing;
USE phonefinancing;

# Run schema
SOURCE Backend/Database/schema.sql;
```

### Step 2: Backend Configuration

Edit `Backend/src/API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=phonefinancing;User=root;Password=yourpassword;"
  },
  "Jwt": {
    "SecretKey": "YOUR_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "PhoneFinancingAPI"
  }
}
```

Run backend:
```bash
cd Backend/src/API
dotnet run
```

Access admin: `https://localhost:5001/Admin`

### Step 3: Android App Configuration

Edit `app/src/main/java/com/example/lockp/api/ApiClient.kt`:

```kotlin
private const val BASE_URL = "https://your-server.com"
```

Build APK:
```bash
./gradlew assembleRelease
```

### Step 4: Device Provisioning

**Method 1: ADB (Testing)**
```bash
# Factory reset device
# Skip Google account setup
# Enable USB debugging

adb install app-release.apk
adb shell dpm set-device-owner com.example.lockp/.admin.DeviceOwnerReceiver
```

**Method 2: QR Code (Production)**
- Generate QR code with provisioning data
- Tap screen 6 times during setup
- Scan QR code

## Usage Workflow

### Admin: Create Customer & Payment Plan

1. Open admin dashboard: `https://localhost:5001/Admin`
2. Go to **Customers** → **Create**
3. Fill in:
   - Customer: Name, phone, email
   - Device: Select registered device
   - Payment Plan:
     - Phone Model: "Samsung Galaxy A52"
     - Total Amount: $800
     - Deposit: $400
     - Duration: 9 weeks
     - Grace Period: 48 hours
4. Click **Create**

System automatically:
- Creates 9 weekly payments of $44.44
- Sets due dates (Week 1: Jan 8, Week 2: Jan 15, etc.)
- Activates payment plan

### Customer: View Payment Schedule

1. Open app on device
2. Tap **View Payment Schedule**
3. See:
   - Phone model and total price
   - Deposit paid
   - Remaining balance
   - Progress bar
   - Next payment due
   - Full schedule with status (Paid/Pending/Overdue)

### Admin: Confirm Payment

1. Go to **Payments** in admin dashboard
2. Find pending payment
3. Click **Confirm Payment**
4. Enter:
   - Transaction reference
   - Payment method (Cash/Mobile Money/etc.)
5. Click **Confirm**

System automatically:
- Marks payment as paid
- Checks if device should unlock
- Sends unlock command if no overdue payments
- Updates payment plan progress

### Automatic Locking

When payment is overdue:
1. System checks on device check-in (every 15 minutes)
2. If payment due date + grace period passed
3. Creates lock command
4. Device receives command on next check-in
5. Device locks and shows:
   - "Device Locked"
   - "Amount Due: $44.44"
   - "PAY NOW" button
   - Call Support button
   - Emergency Call button

### Manual Lock/Unlock

Admin can manually lock/unlock:
1. Go to **Devices**
2. Find device
3. Click **Lock** or **Unlock**
4. Command sent on next check-in

## Payment Schedule Example

**Phone**: Samsung Galaxy A52  
**Total**: $800  
**Deposit**: $400  
**Remaining**: $400  
**Duration**: 9 weeks  
**Weekly**: $44.44  

| Week | Amount  | Due Date  | Status  |
|------|---------|-----------|---------|
| 1    | $44.44  | Jan 8     | ✓ Paid  |
| 2    | $44.44  | Jan 15    | ✓ Paid  |
| 3    | $44.44  | Jan 22    | ⚠ Overdue |
| 4    | $44.44  | Jan 29    | ○ Pending |
| 5    | $44.44  | Feb 5     | ○ Pending |
| 6    | $44.44  | Feb 12    | ○ Pending |
| 7    | $44.44  | Feb 19    | ○ Pending |
| 8    | $44.44  | Feb 26    | ○ Pending |
| 9    | $44.44  | Mar 5     | ○ Pending |

**Progress**: 2/9 weeks paid (22%)  
**Remaining**: $355.56  

## Security Features

### Android App
- Device Owner (cannot be uninstalled)
- Factory reset protection
- Root detection
- Command signature verification
- Encrypted local storage

### Backend
- JWT authentication
- Command signing
- Replay attack prevention
- One-time use commands
- Timestamp validation
- Secure password hashing

### Legal Compliance
- Emergency calls always available
- Customer agreement required
- Grace period before locking
- Immediate unlock after payment
- No data encryption or deletion
- Transparent lock screen

## Monitoring & Alerts

### Admin Dashboard Shows:
- Total devices
- Active devices
- Locked devices
- Overdue payments count
- Devices with overdue payments (highlighted)
- Recent activity log

### Notifications:
- Overdue payments displayed prominently
- Manual lock/unlock options
- Device check-in status
- Payment confirmation success

## Troubleshooting

### Device Not Locking

**Check**:
1. Device last check-in time (should be < 15 min)
2. Payment status (should be "Overdue")
3. Grace period expired
4. Commands table for pending lock command

**Solution**:
- Wait for next check-in
- Or manually lock from admin dashboard

### Device Not Unlocking

**Check**:
1. Payment confirmed in database
2. Other overdue payments (device unlocks only when ALL overdue cleared)
3. Commands table for unlock command

**Solution**:
- Confirm all overdue payments
- Or manually unlock from admin dashboard

### Device Not Checking In

**Check**:
1. Internet connection
2. API server running
3. Correct API URL in app
4. Device Owner status

**Solution**:
- Check device logs: `adb logcat | grep LockP`
- Verify API URL configuration
- Restart check-in service

## Production Checklist

### Backend
- [ ] Update MySQL connection string
- [ ] Change JWT secret key
- [ ] Change command signing key
- [ ] Enable HTTPS with SSL certificate
- [ ] Set up database backups
- [ ] Configure logging
- [ ] Set up monitoring
- [ ] Create admin user accounts
- [ ] Configure firewall

### Android App
- [ ] Update API URL to production
- [ ] Update server public key
- [ ] Sign APK with release keystore
- [ ] Test Device Owner provisioning
- [ ] Test lock/unlock flow
- [ ] Test emergency calls
- [ ] Test payment schedule viewing

### Legal
- [ ] Customer agreement prepared
- [ ] Terms of service clear
- [ ] Privacy policy published
- [ ] Grace period documented
- [ ] Support contact available
- [ ] Dispute resolution process

## Support

### For Customers
- Call support button in lock screen
- Emergency calls always available
- Payment schedule visible in app

### For Admins
- Dashboard shows all device status
- Manual override available
- Activity logs for audit
- Payment confirmation interface

## Files Structure

```
.
├── app/                          # Android App (Kotlin)
│   └── src/main/java/com/example/lockp/
│       ├── admin/                # Device Owner
│       ├── controller/           # Lock/Policy
│       ├── service/              # Check-in
│       ├── api/                  # API Client
│       ├── ui/                   # Activities
│       └── storage/              # Secure Storage
│
├── Backend/                      # ASP.NET Core
│   ├── src/
│   │   ├── Domain/               # Entities
│   │   ├── Application/          # CQRS
│   │   ├── Infrastructure/       # Database
│   │   └── API/                  # Controllers & Pages
│   ├── Database/
│   │   └── schema.sql            # MySQL Schema
│   └── README.md                 # Backend Guide
│
├── README.md                     # Main README
├── DEPLOYMENT_GUIDE.md           # Deployment
├── SECURITY_CHECKLIST.md         # Security
├── API_DOCUMENTATION.md          # API Docs
└── COMPLETE_SYSTEM_GUIDE.md      # This file
```

## Summary

This is a complete, production-ready phone financing lock system that:
- ✅ Uses legitimate Android Enterprise Device Owner
- ✅ Automatically locks on payment default
- ✅ Shows payment schedule to customers
- ✅ Provides admin dashboard for management
- ✅ Automatically unlocks on payment
- ✅ Maintains emergency access
- ✅ Fully reversible and legal
- ✅ Scalable to thousands of devices
- ✅ Secure and auditable

The system is ready for deployment and use in legitimate device financing operations.
