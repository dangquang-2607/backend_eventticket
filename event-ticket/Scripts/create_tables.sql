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
        CONSTRAINT FK_Events_Users FOREIGN KEY (CreatedBy) REFERENCES UserAccounts(Id)
    );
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

IF EXISTS (SELECT * 
           FROM sys.columns 
           WHERE object_id = OBJECT_ID('EventRegistrations') 
             AND name = 'AttendeeEmail')
BEGIN
    ALTER TABLE EventRegistrations DROP COLUMN AttendeeEmail;
    PRINT 'Đã xóa cột AttendeeEmail khỏi bảng EventRegistrations.';
END