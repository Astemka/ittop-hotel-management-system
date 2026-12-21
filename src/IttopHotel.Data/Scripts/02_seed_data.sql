-- 02_seed_data.sql
-- Idempotent seed data

-- Booking statuses (fixed IDs)
IF NOT EXISTS (SELECT 1 FROM dbo.BookingStatuses WHERE Id = 1)
    INSERT INTO dbo.BookingStatuses (Id, Name) VALUES (1, N'Confirmed');
IF NOT EXISTS (SELECT 1 FROM dbo.BookingStatuses WHERE Id = 2)
    INSERT INTO dbo.BookingStatuses (Id, Name) VALUES (2, N'Cancelled');
IF NOT EXISTS (SELECT 1 FROM dbo.BookingStatuses WHERE Id = 3)
    INSERT INTO dbo.BookingStatuses (Id, Name) VALUES (3, N'CheckedIn');
IF NOT EXISTS (SELECT 1 FROM dbo.BookingStatuses WHERE Id = 4)
    INSERT INTO dbo.BookingStatuses (Id, Name) VALUES (4, N'CheckedOut');

-- Roles
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Admin')
    INSERT INTO dbo.Roles (Name, Description) VALUES (N'Admin', N'Administrator');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Customer')
    INSERT INTO dbo.Roles (Name, Description) VALUES (N'Customer', N'Customer');

-- Room types
IF NOT EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE Name = N'Standard Double')
    INSERT INTO dbo.RoomTypes (Name, Description, BaseCapacity, BasePrice)
    VALUES (N'Standard Double', N'Standard room with double bed', 2, 3500.00);
IF NOT EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE Name = N'Suite')
    INSERT INTO dbo.RoomTypes (Name, Description, BaseCapacity, BasePrice)
    VALUES (N'Suite', N'Spacious suite', 4, 8000.00);

-- Rooms
DECLARE @StandardTypeId INT = (SELECT TOP 1 Id FROM dbo.RoomTypes WHERE Name = N'Standard Double');
DECLARE @SuiteTypeId INT = (SELECT TOP 1 Id FROM dbo.RoomTypes WHERE Name = N'Suite');

IF NOT EXISTS (SELECT 1 FROM dbo.Rooms WHERE Number = N'101')
    INSERT INTO dbo.Rooms (Number, RoomTypeId, Floor, Description, ImageUrl, IsActive)
    VALUES (N'101', @StandardTypeId, 1, N'Standard room 101', NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Rooms WHERE Number = N'102')
    INSERT INTO dbo.Rooms (Number, RoomTypeId, Floor, Description, ImageUrl, IsActive)
    VALUES (N'102', @StandardTypeId, 1, N'Standard room 102', NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Rooms WHERE Number = N'201')
    INSERT INTO dbo.Rooms (Number, RoomTypeId, Floor, Description, ImageUrl, IsActive)
    VALUES (N'201', @SuiteTypeId, 2, N'Suite 201', NULL, 1);

-- Services
IF NOT EXISTS (SELECT 1 FROM dbo.Services WHERE Name = N'Wi-Fi')
    INSERT INTO dbo.Services (Name, Description, Price, IsActive) VALUES (N'Wi-Fi', N'Wireless internet', 0.00, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Services WHERE Name = N'Breakfast')
    INSERT INTO dbo.Services (Name, Description, Price, IsActive) VALUES (N'Breakfast', N'Breakfast buffet', 500.00, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Services WHERE Name = N'Parking')
    INSERT INTO dbo.Services (Name, Description, Price, IsActive) VALUES (N'Parking', N'Parking spot', 300.00, 1);

-- Inventory items
IF NOT EXISTS (SELECT 1 FROM dbo.InventoryItems WHERE Name = N'TV')
    INSERT INTO dbo.InventoryItems (Name, Description, Unit) VALUES (N'TV', N'Television', N'pcs');
IF NOT EXISTS (SELECT 1 FROM dbo.InventoryItems WHERE Name = N'Air Conditioner')
    INSERT INTO dbo.InventoryItems (Name, Description, Unit) VALUES (N'Air Conditioner', N'Air conditioning unit', N'pcs');
IF NOT EXISTS (SELECT 1 FROM dbo.InventoryItems WHERE Name = N'Mini-bar')
    INSERT INTO dbo.InventoryItems (Name, Description, Unit) VALUES (N'Mini-bar', N'Mini bar fridge', N'pcs');
