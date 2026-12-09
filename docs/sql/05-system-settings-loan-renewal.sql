SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH('dbo.MemberTypes', 'AllowDuplicateBook') IS NULL
    BEGIN
        ALTER TABLE dbo.MemberTypes ADD AllowDuplicateBook bit NOT NULL
            CONSTRAINT DF_MemberTypes_AllowDuplicateBook DEFAULT (0) WITH VALUES;
    END;

    IF COL_LENGTH('dbo.MemberTypes', 'RenewalDays') IS NULL
    BEGIN
        ALTER TABLE dbo.MemberTypes ADD RenewalDays int NULL;
        EXEC sp_executesql N'
            UPDATE dbo.MemberTypes SET RenewalDays = LoanPeriodDays WHERE RenewalDays IS NULL;
            ALTER TABLE dbo.MemberTypes ALTER COLUMN RenewalDays int NOT NULL;
            ALTER TABLE dbo.MemberTypes ADD CONSTRAINT DF_MemberTypes_RenewalDays DEFAULT (14) FOR RenewalDays;
        ';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_MemberTypes_RenewalDays')
    BEGIN
        EXEC sp_executesql N'
            ALTER TABLE dbo.MemberTypes WITH CHECK ADD CONSTRAINT CK_MemberTypes_RenewalDays CHECK (RenewalDays BETWEEN 1 AND 365);
        ';
    END;

    IF OBJECT_ID('dbo.SystemSettings', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.SystemSettings
        (
            [Key] nvarchar(100) NOT NULL CONSTRAINT PK_SystemSettings PRIMARY KEY,
            [Value] nvarchar(500) NOT NULL,
            DataType varchar(20) NOT NULL,
            Category nvarchar(100) NOT NULL,
            DisplayName nvarchar(200) NOT NULL,
            Description nvarchar(500) NULL,
            UpdatedBy nvarchar(200) NULL,
            UpdatedAt datetime2(0) NULL
        );
    END;

    IF OBJECT_ID('dbo.LoanItemRenewals', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LoanItemRenewals
        (
            RenewalId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoanItemRenewals PRIMARY KEY,
            LoanItemId int NOT NULL,
            EmployeeId int NULL,
            RenewedAt datetime2(0) NOT NULL CONSTRAINT DF_LoanItemRenewals_RenewedAt DEFAULT (SYSDATETIME()),
            PreviousDueAt datetime2(0) NOT NULL,
            NewDueAt datetime2(0) NOT NULL,
            CONSTRAINT FK_LoanItemRenewals_LoanItems FOREIGN KEY (LoanItemId) REFERENCES dbo.LoanItems(LoanItemId),
            CONSTRAINT FK_LoanItemRenewals_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId),
            CONSTRAINT CK_LoanItemRenewals_DueAt CHECK (NewDueAt > PreviousDueAt)
        );
        CREATE INDEX IX_LoanItemRenewals_LoanItemId ON dbo.LoanItemRenewals(LoanItemId, RenewedAt DESC);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE [Key] = N'Acquisition.MaxQuantityPerItem')
        INSERT dbo.SystemSettings([Key],[Value],DataType,Category,DisplayName,Description)
        VALUES(N'Acquisition.MaxQuantityPerItem',N'2000','Integer',N'Nhập kho',N'Số bản tối đa mỗi đầu sách',N'Giới hạn số bản nhập của một đầu sách trên một phiếu.');

    IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE [Key] = N'Acquisition.MaxItemsPerBatch')
        INSERT dbo.SystemSettings([Key],[Value],DataType,Category,DisplayName,Description)
        VALUES(N'Acquisition.MaxItemsPerBatch',N'100','Integer',N'Nhập kho',N'Số đầu sách tối đa mỗi phiếu',N'Giới hạn số đầu sách khác nhau trên một phiếu nhập.');

    IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE [Key] = N'Loan.BlockBorrowWhenOverdue')
        INSERT dbo.SystemSettings([Key],[Value],DataType,Category,DisplayName,Description)
        VALUES(N'Loan.BlockBorrowWhenOverdue',N'true','Boolean',N'Lưu thông',N'Chặn mượn khi có sách quá hạn',N'Không cho lập phiếu mượn mới khi bạn đọc còn sách quá hạn.');

    IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE [Key] = N'Member.DefaultCardValidityMonths')
        INSERT dbo.SystemSettings([Key],[Value],DataType,Category,DisplayName,Description)
        VALUES(N'Member.DefaultCardValidityMonths',N'12','Integer',N'Thẻ bạn đọc',N'Thời hạn thẻ mặc định (tháng)',N'Thời hạn áp dụng khi cấp thẻ mà không nhập ngày hết hạn.');

    IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE [Key] = N'System.LibraryName')
        INSERT dbo.SystemSettings([Key],[Value],DataType,Category,DisplayName,Description)
        VALUES(N'System.LibraryName',N'THƯ VIỆN SLIB','String',N'Hệ thống',N'Tên thư viện',N'Tên hiển thị trên phiếu mượn và thẻ bạn đọc.');

    COMMIT TRANSACTION;
    PRINT N'Đã cập nhật cấu hình hệ thống và nghiệp vụ gia hạn.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;