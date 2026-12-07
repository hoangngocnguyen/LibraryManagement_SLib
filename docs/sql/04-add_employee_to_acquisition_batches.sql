/* Add EmployeeId (creator) to AcquisitionBatches. */
IF COL_LENGTH(N'dbo.AcquisitionBatches', N'EmployeeId') IS NULL
BEGIN
    ALTER TABLE dbo.AcquisitionBatches
        ADD EmployeeId INT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AcquisitionBatches_Employees')
BEGIN
    ALTER TABLE dbo.AcquisitionBatches
        ADD CONSTRAINT FK_AcquisitionBatches_Employees
            FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AcquisitionBatches') AND name = N'IX_AcquisitionBatches_EmployeeId')
BEGIN
    CREATE INDEX IX_AcquisitionBatches_EmployeeId
        ON dbo.AcquisitionBatches(EmployeeId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AcquisitionBatches') AND name = N'IX_AcquisitionBatches_AcquisitionDate')
BEGIN
    CREATE INDEX IX_AcquisitionBatches_AcquisitionDate
        ON dbo.AcquisitionBatches(AcquisitionDate DESC, BatchId DESC);
END;
GO
