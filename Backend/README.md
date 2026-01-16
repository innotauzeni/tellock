# Phone Financing Lock System - Backend

ASP.NET Core Web API with Admin Dashboard for managing device financing and payment schedules.

## Features

### API Endpoints
- Device registration and management
- Payment plan creation with automatic schedule generation
- Payment confirmation and tracking
- Automatic lock/unlock commands based on payment status
- Device check-in and command delivery

### Admin Web Dashboard
- Real-time dashboard with statistics
- Device management (view, lock, unlock)
- Customer and payment plan creation
- Payment confirmation interface
- Overdue payment notifications
- Activity logs

## Technology Stack

- ASP.NET Core 7.0
- Entity Framework Core with MySQL
- MediatR (CQRS pattern)
- Razor Pages (Admin UI)
- JWT Authentication
- Clean Architecture

## Prerequisites

- .NET 7.0 SDK or later
- MySQL 8.0 or later
- Visual Studio 2022 or VS Code

## Setup Instructions

### 1. Database Setup

```bash
# Create MySQL database
mysql -u root -p
CREATE DATABASE phonefinancing;
USE phonefinancing;

# Run schema
SOURCE Database/schema.sql;
```

### 2. Configuration

Update `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=phonefinancing;User=root;Password=yourpassword;"
  },
  "Jwt": {
    "SecretKey": "YOUR_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "PhoneFinancingAPI"
  },
  "Security": {
    "SigningKey": "YOUR_COMMAND_SIGNING_KEY"
  }
}
```

### 3. Install Dependencies

```bash
cd Backend/src/API
dotnet restore
```

### 4. Run Migrations (Optional - if using EF migrations)

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 5. Run the Application

```bash
dotnet run
```

The API will be available at:
- API: `https://localhost:5001`
- Admin Dashboard: `https://localhost:5001/Admin`
- Swagger: `https://localhost:5001/swagger`

## Admin Dashboard Usage

### Access Admin Dashboard

Navigate to: `https://localhost:5001/Admin`

### Create Customer & Payment Plan

1. Go to **Customers** → **Create**
2. Fill in customer information
3. Select registered device
4. Enter payment plan details:
   - Phone Model (e.g., "Samsung Galaxy A52")
   - Total Amount (e.g., $800)
   - Deposit Amount (e.g., $400)
   - Duration in Weeks (e.g., 9 weeks)
   - Grace Period (e.g., 48 hours)
5. Click **Create**

The system will automatically:
- Create weekly payment schedule
- Calculate weekly payment amount
- Set due dates for each week

### Confirm Payments

1. Go to **Payments**
2. Find pending payment
3. Click **Confirm Payment**
4. Enter transaction reference and payment method
5. Click **Confirm**

The system will automatically:
- Mark payment as paid
- Check if device should be unlocked
- Send unlock command if all overdue payments are cleared
- Mark payment plan as complete if fully paid

### Manual Lock/Unlock

1. Go to **Devices**
2. Find device
3. Click **Lock** or **Unlock** button

Commands are sent to device on next check-in (every 15 minutes).

## API Endpoints

### Device Management

```http
POST /api/devices/register
POST /api/devices/checkin
POST /api/devices/command/confirm
GET  /api/devices/{id}/status
POST /api/devices/{id}/unlock
```

### Payment Management

```http
POST /api/payments/confirm
GET  /api/payments/plan/{planId}
```

### Payment Schedule

```http
GET /api/paymentschedule/device/{deviceId}
```

Returns complete payment schedule with:
- Customer information
- Payment plan details
- Progress summary
- Next payment due
- Full schedule with status

## Payment Flow Example

### Scenario: $800 Phone, $400 Deposit, 9 Weeks

1. **Customer Setup**
   - Total: $800
   - Deposit: $400
   - Remaining: $400
   - Weekly: $44.44 for 9 weeks

2. **Payment Schedule Generated**
   - Week 1: $44.44 due on Jan 8
   - Week 2: $44.44 due on Jan 15
   - ...
   - Week 9: $44.44 due on Mar 5

3. **Automatic Locking**
   - If Week 2 payment not received by Jan 17 (48hr grace)
   - System automatically locks device on next check-in
   - Lock screen shows: "Amount Due: $44.44"

4. **Payment Confirmation**
   - Admin confirms payment in dashboard
   - System immediately sends unlock command
   - Device unlocks on next check-in

5. **Completion**
   - After 9 weeks of payments
   - Payment plan marked as "Completed"
   - Device fully unlocked

## Database Schema

### Key Tables

- **Customers**: Customer information
- **Devices**: Registered devices
- **PaymentPlans**: Payment plan details
- **Payments**: Payment schedule and history
- **Commands**: Lock/unlock commands
- **LockEvents**: Audit log of lock/unlock events
- **AdminUsers**: Admin dashboard users

## Security Features

- JWT authentication for API
- Command signing to prevent tampering
- Replay attack prevention
- One-time use commands
- Timestamp validation
- Secure password hashing for admin users

## Monitoring

The admin dashboard shows:
- Total devices
- Active devices
- Locked devices
- Overdue payments count
- Recent activity log
- Devices with overdue payments

## Troubleshooting

### Device Not Locking

1. Check device last check-in time
2. Verify payment is marked as overdue
3. Check Commands table for pending lock command
4. Ensure device is checking in (every 15 minutes)

### Payment Not Unlocking Device

1. Verify payment was confirmed
2. Check if other payments are still overdue
3. Device unlocks only when ALL overdue payments are cleared
4. Check Commands table for unlock command

### Connection Issues

1. Verify MySQL is running
2. Check connection string in appsettings.json
3. Ensure database exists
4. Check firewall settings

## Production Deployment

1. Update connection string for production database
2. Change JWT secret keys
3. Change command signing key
4. Enable HTTPS
5. Set up database backups
6. Configure logging
7. Set up monitoring
8. Create admin user accounts

## Support

For issues or questions, check:
1. Application logs
2. Database for command status
3. Device check-in logs
4. API error responses
