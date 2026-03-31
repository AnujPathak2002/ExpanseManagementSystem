IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ExpenseManagementDB')
BEGIN
    CREATE DATABASE ExpenseManagementDB;
END
GO

USE ExpenseManagementDB;
GO

-- 1. Users Table
CREATE TABLE Users (
    UserId INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(100) NOT NULL,
    FullName NVARCHAR(100),
    Role NVARCHAR(20) DEFAULT 'User', -- 'Admin', 'User'
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 2. Categories Table
    CategoryId INT PRIMARY KEY IDENTITY(1,1),
    CategoryName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(250),
    Budget DECIMAL(18,2) DEFAULT 0
);

-- 3. Expenses Table
CREATE TABLE Expenses (
    ExpenseId INT PRIMARY KEY IDENTITY(1,1),
    UserId INT FOREIGN KEY REFERENCES Users(UserId),
    CategoryId INT FOREIGN KEY REFERENCES Categories(CategoryId),
    Amount DECIMAL(18,2) NOT NULL,
    ExpenseDate DATETIME DEFAULT GETDATE(),
    Description NVARCHAR(500),
    Status NVARCHAR(20) DEFAULT 'Pending' -- 'Pending', 'Approved', 'Rejected'
);

-- 4. Policies Table
CREATE TABLE Policies (
    PolicyId INT PRIMARY KEY IDENTITY(1,1),
    PolicyName NVARCHAR(100) NOT NULL,
    PolicyContent NVARCHAR(MAX),
    LastUpdated DATETIME DEFAULT GETDATE()
);

-- 5. Notifications Table
CREATE TABLE Notifications (
    NotificationId INT PRIMARY KEY IDENTITY(1,1),
    UserId INT FOREIGN KEY REFERENCES Users(UserId),
    Message NVARCHAR(1000),
    IsRead BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- Initial Data
IF NOT EXISTS (SELECT * FROM Users WHERE Username = 'admin')
BEGIN
    INSERT INTO Users (Username, Password, FullName, Role) VALUES ('admin', 'admin123', 'Administrator', 'Admin');
    INSERT INTO Users (Username, Password, FullName, Role) VALUES ('user', 'user123', 'General User', 'User');
END

IF NOT EXISTS (SELECT * FROM Categories)
BEGIN
    INSERT INTO Categories (CategoryName, Description) VALUES ('Travel', 'Business trips and commuting');
    INSERT INTO Categories (CategoryName, Description) VALUES ('Food', 'Meals and entertainment');
    INSERT INTO Categories (CategoryName, Description) VALUES ('Office Supplies', 'Stationery and equipment');
    INSERT INTO Categories (CategoryName, Description) VALUES ('Utilities', 'Electricity, water, and internet');
END
GO
