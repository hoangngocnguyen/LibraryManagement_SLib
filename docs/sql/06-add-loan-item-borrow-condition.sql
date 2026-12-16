/*
   Run once against the library database before deploying the version that
   records LoanItems.BorrowCondition.

   Active loans can be backfilled from BookCopies because their copy condition
   has not yet been changed by a return. Historical returned/lost rows are left
   NULL because their original condition cannot be reconstructed reliably.
*/

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.LoanItems', 'BorrowCondition') IS NULL
BEGIN
    ALTER TABLE dbo.LoanItems ADD BorrowCondition varchar(20) NULL;
END;
GO

UPDATE li
SET BorrowCondition = bc.CopyCondition
FROM dbo.LoanItems li
JOIN dbo.BookCopies bc ON bc.BookCopyId = li.BookCopyId
WHERE li.ItemStatus = 'Borrowed'
  AND li.BorrowCondition IS NULL;

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = 'CK_LoanItems_BorrowCondition'
      AND parent_object_id = OBJECT_ID('dbo.LoanItems')
)
BEGIN
    ALTER TABLE dbo.LoanItems WITH CHECK
    ADD CONSTRAINT CK_LoanItems_BorrowCondition
    CHECK (BorrowCondition IS NULL OR BorrowCondition IN ('New', 'Good', 'Fair', 'Damaged'));
END;

IF @@TRANCOUNT > 0
    COMMIT TRANSACTION;
GO