/* ===================================================================
   CẬP NHẬT PHÂN QUYỀN N-N (ROLES & EMPLOYEEROLES)
   Database: LibraryManagementDB
   =================================================================== */

USE LibraryManagementDB;
GO

-- 1. Tạo bảng Roles: Roles(RoleID, Name, Description)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Roles')
BEGIN
    CREATE TABLE dbo.Roles
    (
        RoleID      INT IDENTITY(1,1) NOT NULL,
        Name        NVARCHAR(50) NOT NULL,
        Description NVARCHAR(255) NULL,
        CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleID ASC),
        CONSTRAINT UQ_Roles_Name UNIQUE (Name)
    );
    PRINT N'-> Đã tạo bảng dbo.Roles.';
END
GO

-- 2. Thêm các vai trò mặc định (khớp với WebUserRoles trong C#)
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = 'ADMIN')
BEGIN
    INSERT INTO dbo.Roles (Name, Description)
    VALUES (N'ADMIN', N'Quản trị viên hệ thống');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = 'EMPLOYEE')
BEGIN
    INSERT INTO dbo.Roles (Name, Description)
    VALUES (N'EMPLOYEE', N'Nhân viên thư viện');
END
GO

-- 3. Tạo bảng mapping EmployeeRoles (Quan hệ N-N)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'EmployeeRoles')
BEGIN
    CREATE TABLE dbo.EmployeeRoles
    (
        EmployeeId INT NOT NULL,
        RoleId     INT NOT NULL,
        AssignedAt DATETIME NOT NULL CONSTRAINT DF_EmployeeRoles_AssignedAt DEFAULT GETDATE(),
        CONSTRAINT PK_EmployeeRoles PRIMARY KEY CLUSTERED (EmployeeId ASC, RoleId ASC),
        CONSTRAINT FK_EmployeeRoles_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId) ON DELETE CASCADE,
        CONSTRAINT FK_EmployeeRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleID) ON DELETE CASCADE
    );
    PRINT N'-> Đã tạo bảng mapping dbo.EmployeeRoles.';
END
GO

-- 4. Map dữ liệu nhân viên hiện có sang bảng EmployeeRoles (nếu chưa có role nào)
DECLARE @AdminRoleId INT = (SELECT TOP 1 RoleID FROM dbo.Roles WHERE Name = 'ADMIN');
DECLARE @EmployeeRoleId INT = (SELECT TOP 1 RoleID FROM dbo.Roles WHERE Name = 'EMPLOYEE');
DECLARE @FirstEmployeeId INT = (SELECT MIN(EmployeeId) FROM dbo.Employees);

INSERT INTO dbo.EmployeeRoles (EmployeeId, RoleId)
SELECT
    e.EmployeeId,
    CASE
        WHEN e.EmployeeId = @FirstEmployeeId OR e.Email LIKE '%ADMIN%'
            THEN @AdminRoleId
        ELSE @EmployeeRoleId
    END
FROM dbo.Employees e
WHERE @AdminRoleId IS NOT NULL
  AND @EmployeeRoleId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.EmployeeRoles er
      WHERE er.EmployeeId = e.EmployeeId
  );

PRINT N'-> Đã map dữ liệu nhân viên sang dbo.EmployeeRoles.';
GO