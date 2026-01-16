# Phone Financing Lock System - Project Structure

## 1. Android Application (Java)
```
LockP/
├── app/
│   └── src/main/java/com/example/lockp/
│       ├── admin/
│       │   ├── DeviceOwnerReceiver.java
│       │   └── BootReceiver.java
│       ├── controller/
│       │   ├── LockController.java
│       │   └── PolicyController.java
│       ├── service/
│       │   ├── CheckInService.java
│       │   └── CommandExecutorService.java
│       ├── api/
│       │   ├── ApiClient.java
│       │   └── models/
│       ├── storage/
│       │   └── SecureStorage.java
│       ├── security/
│       │   └── SecurityValidator.java
│       └── ui/
│           ├── LockScreenActivity.java
│           └── EnrollmentActivity.java
```

## 2. Backend System (ASP.NET Core)
```
PhoneFinancingAPI/
├── src/
│   ├── Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   └── ValueObjects/
│   ├── Application/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── DTOs/
│   │   └── Interfaces/
│   ├── Infrastructure/
│   │   ├── Persistence/
│   │   ├── Security/
│   │   └── Services/
│   └── API/
│       └── Controllers/
```

## 3. Database Schema (PostgreSQL)
- Customers
- Devices
- PaymentPlans
- Payments
- LockEvents
- Commands
- AuditLogs
