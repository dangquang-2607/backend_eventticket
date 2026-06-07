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
ELSE
BEGIN
    -- Kiểm tra nếu tồn tại foreign key cũ trỏ tới dbo.Admins thì xóa nó đi
    IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK__Events__CreatedB__03F0984C')
    BEGIN
        ALTER TABLE Events DROP CONSTRAINT FK__Events__CreatedB__03F0984C;
        PRINT 'Đã xóa constraint FK__Events__CreatedB__03F0984C cũ.';
    END

    -- Tự động tìm và xóa bất kỳ Foreign Key nào trên cột CreatedBy trỏ tới bảng Admins
    DECLARE @ConstraintName NVARCHAR(200);
    SELECT TOP 1 @ConstraintName = fk.name
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
    INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
    INNER JOIN sys.tables t ON fk.referenced_object_id = t.object_id
    WHERE fk.parent_object_id = OBJECT_ID('Events') 
      AND c.name = 'CreatedBy' 
      AND t.name = 'Admins';

    IF @ConstraintName IS NOT NULL
    BEGIN
        EXEC('ALTER TABLE Events DROP CONSTRAINT ' + @ConstraintName);
        PRINT 'Đã xóa constraint ' + @ConstraintName + ' cũ trỏ tới Admins.';
    END

    -- Tạo foreign key mới chính xác trỏ tới UserAccounts nếu chưa có
    IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Events_Users')
    BEGIN
        ALTER TABLE Events ADD CONSTRAINT FK_Events_Users FOREIGN KEY (CreatedBy) REFERENCES UserAccounts(Id);
        PRINT 'Đã tạo constraint FK_Events_Users trỏ tới UserAccounts.';
    END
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

-- Tự động thêm tài khoản admin nếu chưa tồn tại (sẽ được tạo từ app seed)
-- Để setup admin account: Sử dụng endpoint /api/auth/register hoặc chạy seed logic từ Program.cs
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
        StartSaleDate DATETIME NOT NULL DEFAULT GETDATE(),
        EndSaleDate DATETIME NOT NULL DEFAULT DATEADD(month, 1, GETDATE()),
        IsActive BIT NOT NULL DEFAULT 1,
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

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'IsProtected')
BEGIN
    ALTER TABLE UserAccounts ADD IsProtected BIT NOT NULL DEFAULT 0;
    PRINT 'Đã thêm cột IsProtected vào bảng UserAccounts.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('UserAccounts') AND name = 'LastLoginDate')
BEGIN
    ALTER TABLE UserAccounts ADD LastLoginDate DATETIME NULL;
    PRINT 'Đã thêm cột LastLoginDate vào bảng UserAccounts.';
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserFavorites')
BEGIN
    CREATE TABLE UserFavorites (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        EventId INT NOT NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_UserFavorites_UserAccounts FOREIGN KEY (UserId) REFERENCES UserAccounts(Id),
        CONSTRAINT FK_UserFavorites_Events FOREIGN KEY (EventId) REFERENCES Events(Id),
        CONSTRAINT UQ_UserFavorites_UserEvent UNIQUE (UserId, EventId)
    );
    PRINT 'Đã tạo bảng UserFavorites.';
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Invoices')
BEGIN
    CREATE TABLE Invoices (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        InvoiceCode NVARCHAR(100) NOT NULL UNIQUE,
        UserId INT NOT NULL,
        EventId INT NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        PaymentMethod NVARCHAR(100) NOT NULL,
        PaymentStatus NVARCHAR(50) NOT NULL DEFAULT 'Success',
        IssuedDate DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_Invoices_UserAccounts FOREIGN KEY (UserId) REFERENCES UserAccounts(Id),
        CONSTRAINT FK_Invoices_Events FOREIGN KEY (EventId) REFERENCES Events(Id)
    );
    PRINT 'Đã tạo bảng Invoices.';
END

-- Thêm thông tin người tham dự
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('EventRegistrations') AND name = 'FirstName')
BEGIN
    ALTER TABLE EventRegistrations ADD FirstName NVARCHAR(100) NULL;
    ALTER TABLE EventRegistrations ADD LastName NVARCHAR(100) NULL;
    ALTER TABLE EventRegistrations ADD PhoneNumber NVARCHAR(20) NULL;
    ALTER TABLE EventRegistrations ADD ContactEmail NVARCHAR(255) NULL;
    ALTER TABLE EventRegistrations ADD IdentityCard NVARCHAR(50) NULL;
    ALTER TABLE EventRegistrations ADD Nationality NVARCHAR(100) NULL;
    ALTER TABLE EventRegistrations ADD Country NVARCHAR(100) NULL;
    ALTER TABLE EventRegistrations ADD City NVARCHAR(100) NULL;
    ALTER TABLE EventRegistrations ADD Gender NVARCHAR(20) NULL;
    ALTER TABLE EventRegistrations ADD BirthDate DATETIME NULL;
    PRINT 'Đã thêm các cột thông tin người tham dự vào EventRegistrations.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('TicketTypes') AND name = 'StartSaleDate')
BEGIN
    ALTER TABLE TicketTypes ADD StartSaleDate DATETIME NOT NULL DEFAULT GETDATE();
    PRINT 'Đã thêm cột StartSaleDate vào bảng TicketTypes.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('TicketTypes') AND name = 'EndSaleDate')
BEGIN
    ALTER TABLE TicketTypes ADD EndSaleDate DATETIME NOT NULL DEFAULT DATEADD(month, 1, GETDATE());
    PRINT 'Đã thêm cột EndSaleDate vào bảng TicketTypes.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('TicketTypes') AND name = 'IsActive')
BEGIN
    ALTER TABLE TicketTypes ADD IsActive BIT NOT NULL DEFAULT 1;
    PRINT 'Đã thêm cột IsActive vào bảng TicketTypes.';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Events') AND name = 'ImageUrl')
BEGIN
    ALTER TABLE Events ADD ImageUrl NVARCHAR(500) NULL;
    PRINT 'Đã thêm cột ImageUrl vào bảng Events.';
END