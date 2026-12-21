-- 01_create_schema.sql
-- Idempotent schema for IttopHotel (3NF)

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Email NVARCHAR(256) NOT NULL,
        PasswordHash VARBINARY(64) NOT NULL,
        PasswordSalt VARBINARY(16) NOT NULL,
        FullName NVARCHAR(200) NOT NULL,
        Phone NVARCHAR(30) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Users_Email UNIQUE (Email)
    );
END;

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        CONSTRAINT UQ_Roles_Name UNIQUE (Name)
    );
END;

IF OBJECT_ID(N'dbo.UserRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRoles (
        UserId INT NOT NULL,
        RoleId INT NOT NULL,
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),
        CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.RoomTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomTypes (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RoomTypes PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        BaseCapacity INT NOT NULL,
        BasePrice DECIMAL(18,2) NOT NULL,
        CONSTRAINT UQ_RoomTypes_Name UNIQUE (Name),
        CONSTRAINT CK_RoomTypes_BaseCapacity CHECK (BaseCapacity >= 1),
        CONSTRAINT CK_RoomTypes_BasePrice CHECK (BasePrice >= 0)
    );
END;

IF OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Rooms (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Rooms PRIMARY KEY,
        Number NVARCHAR(10) NOT NULL,
        RoomTypeId INT NOT NULL,
        Floor INT NOT NULL,
        Description NVARCHAR(1000) NULL,
        ImageUrl NVARCHAR(500) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Rooms_IsActive DEFAULT (1),
        CONSTRAINT UQ_Rooms_Number UNIQUE (Number),
        CONSTRAINT CK_Rooms_Floor CHECK (Floor >= 0),
        CONSTRAINT FK_Rooms_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes(Id)
    );
END;

IF OBJECT_ID(N'dbo.BookingStatuses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingStatuses (
        Id INT NOT NULL CONSTRAINT PK_BookingStatuses PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL,
        CONSTRAINT UQ_BookingStatuses_Name UNIQUE (Name)
    );
END;

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bookings PRIMARY KEY,
        UserId INT NOT NULL,
        RoomId INT NOT NULL,
        StatusId INT NOT NULL,
        CheckIn DATE NOT NULL,
        CheckOut DATE NOT NULL,
        GuestCount INT NOT NULL,
        TotalPrice DECIMAL(18,2) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Bookings_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT CK_Bookings_Dates CHECK (CheckOut > CheckIn),
        CONSTRAINT CK_Bookings_GuestCount CHECK (GuestCount >= 1),
        CONSTRAINT CK_Bookings_TotalPrice CHECK (TotalPrice >= 0),
        CONSTRAINT FK_Bookings_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_Bookings_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(Id),
        CONSTRAINT FK_Bookings_BookingStatuses FOREIGN KEY (StatusId) REFERENCES dbo.BookingStatuses(Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_UserId_StatusId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
BEGIN
    CREATE INDEX IX_Bookings_UserId_StatusId ON dbo.Bookings(UserId, StatusId);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_RoomId_CheckIn_CheckOut' AND object_id = OBJECT_ID(N'dbo.Bookings'))
BEGIN
    CREATE INDEX IX_Bookings_RoomId_CheckIn_CheckOut ON dbo.Bookings(RoomId, CheckIn, CheckOut) INCLUDE (StatusId);
END;

IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Services (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Services PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        Price DECIMAL(18,2) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Services_IsActive DEFAULT (1),
        CONSTRAINT UQ_Services_Name UNIQUE (Name),
        CONSTRAINT CK_Services_Price CHECK (Price >= 0)
    );
END;

IF OBJECT_ID(N'dbo.RoomServices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomServices (
        RoomId INT NOT NULL,
        ServiceId INT NOT NULL,
        CONSTRAINT PK_RoomServices PRIMARY KEY (RoomId, ServiceId),
        CONSTRAINT FK_RoomServices_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
        CONSTRAINT FK_RoomServices_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.BookingServices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingServices (
        BookingId INT NOT NULL,
        ServiceId INT NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL,
        CONSTRAINT PK_BookingServices PRIMARY KEY (BookingId, ServiceId),
        CONSTRAINT CK_BookingServices_Quantity CHECK (Quantity >= 1),
        CONSTRAINT CK_BookingServices_UnitPrice CHECK (UnitPrice >= 0),
        CONSTRAINT FK_BookingServices_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings(Id) ON DELETE CASCADE,
        CONSTRAINT FK_BookingServices_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id)
    );
END;

IF OBJECT_ID(N'dbo.SeasonalPrices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeasonalPrices (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SeasonalPrices PRIMARY KEY,
        RoomTypeId INT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        Multiplier DECIMAL(5,2) NOT NULL,
        CONSTRAINT CK_SeasonalPrices_Dates CHECK (EndDate > StartDate),
        CONSTRAINT CK_SeasonalPrices_Multiplier CHECK (Multiplier > 0),
        CONSTRAINT FK_SeasonalPrices_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes(Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SeasonalPrices_RoomTypeId_StartDate_EndDate' AND object_id = OBJECT_ID(N'dbo.SeasonalPrices'))
BEGIN
    CREATE INDEX IX_SeasonalPrices_RoomTypeId_StartDate_EndDate ON dbo.SeasonalPrices(RoomTypeId, StartDate, EndDate);
END;

IF OBJECT_ID(N'dbo.InventoryItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryItems (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryItems PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        Unit NVARCHAR(50) NOT NULL,
        CONSTRAINT UQ_InventoryItems_Name UNIQUE (Name)
    );
END;

IF OBJECT_ID(N'dbo.RoomInventories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomInventories (
        RoomId INT NOT NULL,
        InventoryItemId INT NOT NULL,
        Quantity INT NOT NULL,
        CONSTRAINT PK_RoomInventories PRIMARY KEY (RoomId, InventoryItemId),
        CONSTRAINT CK_RoomInventories_Quantity CHECK (Quantity >= 0),
        CONSTRAINT FK_RoomInventories_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
        CONSTRAINT FK_RoomInventories_InventoryItems FOREIGN KEY (InventoryItemId) REFERENCES dbo.InventoryItems(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Messages (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
        UserId INT NOT NULL,
        [Text] NVARCHAR(2000) NOT NULL,
        IsRead BIT NOT NULL CONSTRAINT DF_Messages_IsRead DEFAULT (0),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Messages_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_Messages_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Messages_IsRead_CreatedAt' AND object_id = OBJECT_ID(N'dbo.Messages'))
BEGIN
    CREATE INDEX IX_Messages_IsRead_CreatedAt ON dbo.Messages(IsRead, CreatedAt);
END;
