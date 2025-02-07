USE [Quoting]
GO
SET NUMERIC_ROUNDABORT OFF
GO
SET ANSI_PADDING, ANSI_WARNINGS, CONCAT_NULL_YIELDS_NULL, ARITHABORT, QUOTED_IDENTIFIER, ANSI_NULLS ON
GO
SET XACT_ABORT ON
GO
SET TRANSACTION ISOLATION LEVEL Serializable
GO
BEGIN TRANSACTION
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Inserting Into Quote.QuoteRequestStatus'
GO

INSERT INTO Quote.QuoteRequestStatus
(
	QuoteRequestStatus,
	QuoteStatusDescription,
	CreatedBy,
	CreatedDate,
	QuoteRequestStatusTypeID
)
VALUES
(
	'NoBusinessUnitFound',    --QuoteRequestStatus
	'No Business Unit Found', --QuoteStatusDescription
	21936,                    --CreatedBy
	GETDATE(),                --CreatedDate
	2                         --QuoteRequestStatusTypeID
),
(
	'UnhandledException',    --QuoteRequestStatus
	'An Unhandled Exception Occured', --QuoteStatusDescription
	28537,                    --CreatedBy
	GETDATE(),                --CreatedDate
	2                         --QuoteRequestStatusTypeID
)

GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
COMMIT TRANSACTION
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
-- This statement writes to the SQL Server Log so SQL Monitor can show this deployment.
IF HAS_PERMS_BY_NAME(N'sys.xp_logevent', N'OBJECT', N'EXECUTE') = 1
BEGIN
    DECLARE @databaseName AS nvarchar(2048), @eventMessage AS nvarchar(2048)
    SET @databaseName = REPLACE(REPLACE(DB_NAME(), N'\', N'\\'), N'"', N'\"')
    SET @eventMessage = N'Redgate SQL Compare: { "deployment": { "description": "Redgate SQL Compare deployed to ' + @databaseName + N'", "database": "' + @databaseName + N'" }}'
    EXECUTE sys.xp_logevent 55000, @eventMessage
END
GO
DECLARE @Success AS BIT
SET @Success = 1
SET NOEXEC OFF
IF (@Success = 1) PRINT 'The database update succeeded'
ELSE BEGIN
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION
    PRINT 'The database update failed'
END
GO