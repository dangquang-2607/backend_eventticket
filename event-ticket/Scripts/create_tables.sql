IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserAccounts')
BEGIN
    CREATE TABLE UserAccounts (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserName NVARCHAR(100) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(255) NOT NULL,
        Salt NVARCHAR(255) NOT NULL,
        Role NVARCHAR(50) NOT NULL DEFAULT 'user',
        Email NVARCHAR(255) NOT NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Events')
BEGIN
    CREATE TABLE Events (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Title NVARCHAR(200) NOT NULL,
        Description NVARCHAR(MAX),
        Location NVARCHAR(255),
        StartTime DATETIME NOT NULL,
        EndTime DATETIME NOT NULL,
        CreatedBy INT NOT NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Draft',
        MaxAttendees INT NOT NULL DEFAULT 0,
        TicketPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
        RegisteredCount INT NOT NULL DEFAULT 0,
        IsRegistrationOpen BIT NOT NULL DEFAULT 1,
        CONSTRAINT FK_Events_Users FOREIGN KEY (CreatedBy) REFERENCES UserAccounts(Id)
    );
END

-- Thêm các cột vào bảng Events nếu chưa tồn tại
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'UpdatedAt')
BEGIN
    ALTER TABLE Events ADD UpdatedAt DATETIME NULL;
    PRINT 'Đã thêm cột UpdatedAt vào bảng Events.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'Status')
BEGIN
    ALTER TABLE Events ADD Status NVARCHAR(50) NOT NULL DEFAULT 'Draft';
    PRINT 'Đã thêm cột Status vào bảng Events.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'MaxAttendees')
BEGIN
    ALTER TABLE Events ADD MaxAttendees INT NOT NULL DEFAULT 0;
    PRINT 'Đã thêm cột MaxAttendees vào bảng Events.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'TicketPrice')
BEGIN
    ALTER TABLE Events ADD TicketPrice DECIMAL(18,2) NOT NULL DEFAULT 0;
    PRINT 'Đã thêm cột TicketPrice vào bảng Events.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'RegisteredCount')
BEGIN
    ALTER TABLE Events ADD RegisteredCount INT NOT NULL DEFAULT 0;
    PRINT 'Đã thêm cột RegisteredCount vào bảng Events.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'IsRegistrationOpen')
BEGIN
    ALTER TABLE Events ADD IsRegistrationOpen BIT NOT NULL DEFAULT 1;
    PRINT 'Đã thêm cột IsRegistrationOpen vào bảng Events.';
END
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EventRegistrations')
BEGIN
    CREATE TABLE EventRegistrations (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        EventId INT NOT NULL,
        UserId INT NOT NULL,
        AttendeeEmail NVARCHAR(255) NOT NULL,
        RegistrationDate DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_EventRegistrations_Events FOREIGN KEY (EventId) REFERENCES Events(Id),
        CONSTRAINT FK_EventRegistrations_UserAccounts FOREIGN KEY (UserId) REFERENCES UserAccounts(Id),
        CONSTRAINT UQ_EventRegistration_UserEvent UNIQUE (EventId, UserId)
    );
END

-- Tự động thêm tài khoản admin nếu chưa tồn tại
IF NOT EXISTS (SELECT 1 FROM UserAccounts WHERE UserName = 'admin')
BEGIN

    DECLARE @AdminSalt NVARCHAR(255) = '82ed713d-8ee9-468f-a0bf-a310740d27df'; 
    DECLARE @AdminPasswordHash NVARCHAR(255);
    SET @AdminPasswordHash = 'odVePL6CcfT5fAzro6wirKopg4tAsB0q1KdhtqWI5Mk='; 

    INSERT INTO UserAccounts (UserName, PasswordHash, Salt, Role, Email)
    VALUES (
        'admin',
        @AdminPasswordHash,
        @AdminSalt,
        'Organizer', 
        'lethanhtien.official@gmail.com'
    );
END
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'PendingEmail')
BEGIN
    ALTER TABLE UserAccounts ADD PendingEmail NVARCHAR(255) NULL;
    PRINT 'Đã thêm cột PendingEmail vào bảng UserAccounts.';
END
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'EmailChangeToken')
BEGIN
    ALTER TABLE UserAccounts ADD EmailChangeToken NVARCHAR(MAX) NULL;
    PRINT 'Đã thêm cột EmailChangeToken vào bảng UserAccounts.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'IsLocked')
BEGIN
    ALTER TABLE UserAccounts ADD IsLocked BIT NOT NULL DEFAULT 0;
    PRINT 'Đã thêm cột IsLocked vào bảng UserAccounts.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'LockedAt')
BEGIN
    ALTER TABLE UserAccounts ADD LockedAt DATETIME NULL;
    PRINT 'Đã thêm cột LockedAt vào bảng UserAccounts.';
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TicketTypes')
BEGIN
    CREATE TABLE TicketTypes (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500),
        Price DECIMAL(18,2) NOT NULL,
        Quantity INT NOT NULL,
        QuantitySold INT NOT NULL DEFAULT 0,
        EventId INT NOT NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_TicketTypes_Events FOREIGN KEY (EventId) REFERENCES Events(Id)
    );
    PRINT 'Đã tạo bảng TicketTypes.';
END

IF EXISTS (SELECT * 
           FROM sys.columns 
           WHERE object_id = OBJECT_ID('EventRegistrations') 
             AND name = 'AttendeeEmail')
BEGIN
    ALTER TABLE EventRegistrations DROP COLUMN AttendeeEmail;
    PRINT 'Đã xóa cột AttendeeEmail khỏi bảng EventRegistrations.';
END