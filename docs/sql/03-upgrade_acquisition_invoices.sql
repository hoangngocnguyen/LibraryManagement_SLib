/* Upgrade the existing one-title acquisition batches to invoice headers and lines. */
IF OBJECT_ID(N'dbo.AcquisitionBatches', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AcquisitionBatches
    (
        BatchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcquisitionBatches PRIMARY KEY,
        BatchCode VARCHAR(20) NOT NULL,
        AcquisitionDate DATE NOT NULL,
        SupplierName NVARCHAR(200) NULL,
        Notes NVARCHAR(500) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AcquisitionBatches_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
END;
GO

/* Legacy installations stored these fields on the one-title header. */
IF COL_LENGTH(N'dbo.AcquisitionBatches', N'BookId') IS NOT NULL
    ALTER TABLE dbo.AcquisitionBatches ALTER COLUMN BookId INT NULL;
IF COL_LENGTH(N'dbo.AcquisitionBatches', N'UnitPrice') IS NOT NULL
    ALTER TABLE dbo.AcquisitionBatches ALTER COLUMN UnitPrice DECIMAL(18,2) NULL;
IF COL_LENGTH(N'dbo.AcquisitionBatches', N'Quantity') IS NOT NULL
    ALTER TABLE dbo.AcquisitionBatches ALTER COLUMN Quantity INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AcquisitionBatches') AND name = N'UX_AcquisitionBatches_BatchCode')
    CREATE UNIQUE INDEX UX_AcquisitionBatches_BatchCode ON dbo.AcquisitionBatches(BatchCode);
GO

IF OBJECT_ID(N'dbo.AcquisitionBatchItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AcquisitionBatchItems
    (
        BatchItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcquisitionBatchItems PRIMARY KEY,
        BatchId INT NOT NULL,
        BookId INT NOT NULL,
        UnitPrice DECIMAL(18,2) NULL,
        Quantity INT NOT NULL,
        CONSTRAINT FK_AcquisitionBatchItems_Batches FOREIGN KEY (BatchId) REFERENCES dbo.AcquisitionBatches(BatchId),
        CONSTRAINT FK_AcquisitionBatchItems_Books FOREIGN KEY (BookId) REFERENCES dbo.Books(BookId),
        CONSTRAINT CK_AcquisitionBatchItems_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_AcquisitionBatchItems_UnitPrice CHECK (UnitPrice IS NULL OR UnitPrice >= 0)
    );
END;
GO

/* Move each old header into a single detail row, preserving its original batch and price. */
IF COL_LENGTH(N'dbo.AcquisitionBatches', N'BookId') IS NOT NULL
BEGIN
    INSERT dbo.AcquisitionBatchItems(BatchId, BookId, UnitPrice, Quantity)
    SELECT ab.BatchId, ab.BookId, ab.UnitPrice, CASE WHEN ISNULL(ab.Quantity, 0) < 1 THEN 1 ELSE ab.Quantity END
    FROM dbo.AcquisitionBatches ab
    WHERE ab.BookId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.AcquisitionBatchItems bi WHERE bi.BatchId = ab.BatchId AND bi.BookId = ab.BookId);
END;
GO

IF COL_LENGTH(N'dbo.BookCopies', N'BatchId') IS NULL
    ALTER TABLE dbo.BookCopies ADD BatchId INT NULL;
IF COL_LENGTH(N'dbo.BookCopies', N'BatchItemId') IS NULL
    ALTER TABLE dbo.BookCopies ADD BatchItemId INT NULL;
IF COL_LENGTH(N'dbo.BookCopies', N'IsActive') IS NULL
    ALTER TABLE dbo.BookCopies ADD IsActive BIT NOT NULL CONSTRAINT DF_BookCopies_IsActive_Upgrade DEFAULT (1) WITH VALUES;
GO

UPDATE cp
SET cp.BatchItemId = bi.BatchItemId
FROM dbo.BookCopies cp
JOIN dbo.AcquisitionBatchItems bi ON bi.BatchId = cp.BatchId AND bi.BookId = cp.BookId
WHERE cp.BatchId IS NOT NULL AND cp.BatchItemId IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookCopies_AcquisitionBatches')
    ALTER TABLE dbo.BookCopies ADD CONSTRAINT FK_BookCopies_AcquisitionBatches FOREIGN KEY (BatchId) REFERENCES dbo.AcquisitionBatches(BatchId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookCopies_AcquisitionBatchItems')
    ALTER TABLE dbo.BookCopies ADD CONSTRAINT FK_BookCopies_AcquisitionBatchItems FOREIGN KEY (BatchItemId) REFERENCES dbo.AcquisitionBatchItems(BatchItemId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AcquisitionBatchItems') AND name = N'IX_AcquisitionBatchItems_BookId_BatchId')
    CREATE INDEX IX_AcquisitionBatchItems_BookId_BatchId ON dbo.AcquisitionBatchItems(BookId, BatchId);
GO
