-- Phone Financing Lock System Database Schema
-- MySQL

-- Customers Table
CREATE TABLE Customers (
    Id CHAR(36) PRIMARY KEY,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    PhoneNumber VARCHAR(20) NOT NULL,
    Email VARCHAR(255),
    NationalId VARCHAR(50),
    CreatedAt DATETIME NOT NULL,
    Status VARCHAR(20) NOT NULL,
    CONSTRAINT UQ_Customers_PhoneNumber UNIQUE (PhoneNumber),
    INDEX IX_Customers_PhoneNumber (PhoneNumber)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Devices Table
CREATE TABLE Devices (
    Id CHAR(36) PRIMARY KEY,
    IMEI VARCHAR(20) NOT NULL,
    AndroidId VARCHAR(50) NOT NULL,
    Model VARCHAR(100),
    Manufacturer VARCHAR(100),
    OsVersion VARCHAR(20),
    AppVersion VARCHAR(20),
    Status VARCHAR(20) NOT NULL,
    RegisteredAt DATETIME NOT NULL,
    LastCheckIn DATETIME,
    IsLocked BOOLEAN NOT NULL DEFAULT FALSE,
    CustomerId CHAR(36),
    ActivePaymentPlanId CHAR(36),
    CONSTRAINT UQ_Devices_IMEI UNIQUE (IMEI),
    CONSTRAINT UQ_Devices_AndroidId UNIQUE (AndroidId),
    CONSTRAINT FK_Devices_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(Id),
    INDEX IX_Devices_CustomerId (CustomerId),
    INDEX IX_Devices_Status (Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Payment Plans Table
CREATE TABLE PaymentPlans (
    Id CHAR(36) PRIMARY KEY,
    CustomerId CHAR(36) NOT NULL,
    DeviceId CHAR(36) NOT NULL,
    PhoneModel VARCHAR(100) NOT NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    DepositAmount DECIMAL(18,2) NOT NULL,
    RemainingAmount DECIMAL(18,2) NOT NULL,
    WeeklyAmount DECIMAL(18,2) NOT NULL,
    DurationWeeks INT NOT NULL,
    StartDate DATETIME NOT NULL,
    ExpectedEndDate DATETIME NOT NULL,
    CompletedDate DATETIME,
    Status VARCHAR(20) NOT NULL,
    GracePeriodHours INT NOT NULL DEFAULT 48,
    CONSTRAINT FK_PaymentPlans_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(Id),
    CONSTRAINT FK_PaymentPlans_Devices FOREIGN KEY (DeviceId) REFERENCES Devices(Id),
    INDEX IX_PaymentPlans_CustomerId (CustomerId),
    INDEX IX_PaymentPlans_DeviceId (DeviceId),
    INDEX IX_PaymentPlans_Status (Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Payments Table (Payment Schedule & History)
CREATE TABLE Payments (
    Id CHAR(36) PRIMARY KEY,
    PaymentPlanId CHAR(36) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    PaymentDate DATETIME,
    DueDate DATETIME NOT NULL,
    WeekNumber INT NOT NULL,
    Status VARCHAR(20) NOT NULL,
    TransactionReference VARCHAR(100),
    PaymentMethod VARCHAR(50),
    ConfirmedAt DATETIME,
    CONSTRAINT FK_Payments_PaymentPlans FOREIGN KEY (PaymentPlanId) REFERENCES PaymentPlans(Id),
    INDEX IX_Payments_PaymentPlanId (PaymentPlanId),
    INDEX IX_Payments_Status (Status),
    INDEX IX_Payments_DueDate (DueDate)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Lock Events Table
CREATE TABLE LockEvents (
    Id CHAR(36) PRIMARY KEY,
    DeviceId CHAR(36) NOT NULL,
    EventType VARCHAR(20) NOT NULL,
    Reason VARCHAR(500),
    Timestamp DATETIME NOT NULL,
    InitiatedBy CHAR(36),
    IsManual BOOLEAN NOT NULL DEFAULT FALSE,
    RelatedCommandId CHAR(36),
    CONSTRAINT FK_LockEvents_Devices FOREIGN KEY (DeviceId) REFERENCES Devices(Id),
    INDEX IX_LockEvents_DeviceId (DeviceId),
    INDEX IX_LockEvents_Timestamp (Timestamp)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Commands Table
CREATE TABLE Commands (
    Id CHAR(36) PRIMARY KEY,
    DeviceId CHAR(36) NOT NULL,
    Type VARCHAR(20) NOT NULL,
    Payload TEXT,
    Signature VARCHAR(500) NOT NULL,
    CreatedAt DATETIME NOT NULL,
    ExpiresAt DATETIME NOT NULL,
    Status VARCHAR(20) NOT NULL,
    ExecutedAt DATETIME,
    Success BOOLEAN NOT NULL DEFAULT FALSE,
    ErrorMessage TEXT,
    CONSTRAINT FK_Commands_Devices FOREIGN KEY (DeviceId) REFERENCES Devices(Id),
    INDEX IX_Commands_DeviceId_Status (DeviceId, Status),
    INDEX IX_Commands_Status (Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Admin Users Table
CREATE TABLE AdminUsers (
    Id CHAR(36) PRIMARY KEY,
    Username VARCHAR(50) NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Email VARCHAR(255) NOT NULL,
    FullName VARCHAR(100),
    Role VARCHAR(20) NOT NULL,
    CreatedAt DATETIME NOT NULL,
    LastLogin DATETIME,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT UQ_AdminUsers_Username UNIQUE (Username),
    CONSTRAINT UQ_AdminUsers_Email UNIQUE (Email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Insert default admin user (password: Admin@123)
INSERT INTO AdminUsers (Id, Username, PasswordHash, Email, FullName, Role, CreatedAt, IsActive)
VALUES (UUID(), 'admin', '$2a$11$XYZ...', 'admin@lockp.com', 'System Administrator', 'Admin', NOW(), TRUE);


-- UnlockCodes table for one-time unlock codes with audit trail
CREATE TABLE UnlockCodes (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Code NVARCHAR(10) NOT NULL UNIQUE,
    DeviceId UNIQUEIDENTIFIER NOT NULL,
    PaymentNumber INT NOT NULL,
    
    -- Audit Trail
    GeneratedByUserId UNIQUEIDENTIFIER NOT NULL,
    GeneratedByUserName NVARCHAR(100) NOT NULL,
    GeneratedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    GeneratedReason NVARCHAR(500),
    
    -- Usage Tracking
    IsUsed BIT NOT NULL DEFAULT 0,
    UsedAt DATETIME2 NULL,
    UsedByDeviceId NVARCHAR(100) NULL,
    UsedByDeviceModel NVARCHAR(100) NULL,
    
    -- Expiration
    ExpiresAt DATETIME2 NOT NULL,
    
    CONSTRAINT FK_UnlockCodes_Devices FOREIGN KEY (DeviceId) REFERENCES Devices(Id),
    CONSTRAINT FK_UnlockCodes_AdminUsers FOREIGN KEY (GeneratedByUserId) REFERENCES AdminUsers(Id)
);

-- Indexes for UnlockCodes
CREATE INDEX IX_UnlockCodes_DeviceId_IsUsed ON UnlockCodes(DeviceId, IsUsed);
CREATE INDEX IX_UnlockCodes_GeneratedAt ON UnlockCodes(GeneratedAt);
CREATE INDEX IX_UnlockCodes_Code ON UnlockCodes(Code);
