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
PRINT N'Updating [Serviceability].[ConnectBaseProviderProductMapping]'
GO

UPDATE Serviceability.ConnectBaseProviderProductMapping 
SET GraniteProvider = 'Consolidated'
WHERE ProviderName = 'CONSOLIDATED COMMUNICATIONS' AND GraniteProvider = 'FAIRPOINT' AND InactiveDate IS NULL
GO

UPDATE Serviceability.ConnectBaseProviderProductMapping 
SET EbondedCarrier = 1
WHERE ProviderName IN ('AT&T','Comcast','FRONTIER COMMUNICATIONS CORPORATION','Verizon','LUMEN TECHNOLOGIES','Spectrum','Windstream','Brightspeed','Kinetic') AND InactiveDate IS NULL
GO

INSERT INTO Serviceability.ConnectBaseProviderProductMapping
(
    ProviderName,
    ProductName,
    ProductTech,
    GraniteProvider,
    GraniteProductGroup,
    GraniteAccessType,
    Notes,
    CreatedBy,
    CreatedDate,
    UpdatedDate,
    InactiveDate,
    CustomProducts
)
VALUES
(   'FAIRPOINT',    -- ProviderName - varchar(100)
    'Copper',		-- ProductName - varchar(100)
    NULL,			-- ProductTech - varchar(1000)
    'FAIRPOINT',    -- GraniteProvider - varchar(100)
    'COPPER',		-- GraniteProductGroup - varchar(100)
    'DRY LOOP',     -- GraniteAccessType - varchar(100)
    NULL,			-- Notes - varchar(255)
    21936,			-- CreatedBy - int
    GETDATE(),		-- CreatedDate - datetime
     NULL,			-- UpdatedDate - datetime
     NULL,			-- InactiveDate - datetime
     NULL			-- CustomProducts - varchar(150)
),

(   'FAIRPOINT',    -- ProviderName - varchar(100)
    'Copper',		-- ProductName - varchar(100)
     NULL,			-- ProductTech - varchar(1000)
    'FAIRPOINT',    -- GraniteProvider - varchar(100)
    'COPPER',		-- GraniteProductGroup - varchar(100)
    'LINE SHARE',     -- GraniteAccessType - varchar(100)
     NULL,			-- Notes - varchar(255)
    21936,			-- CreatedBy - int
    GETDATE(),		-- CreatedDate - datetime
     NULL,			-- UpdatedDate - datetime
     NULL,			-- InactiveDate - datetime
     NULL			-- CustomProducts - varchar(150)
),

(   'FAIRPOINT',    -- ProviderName - varchar(100)
    'Fiber',		-- ProductName - varchar(100)
     NULL,			-- ProductTech - varchar(1000)
    'FAIRPOINT',    -- GraniteProvider - varchar(100)
    'Fiber',		-- GraniteProductGroup - varchar(100)
    'DRY LOOP',     -- GraniteAccessType - varchar(100)
    NULL,			-- Notes - varchar(255)
    21936,			-- CreatedBy - int
    GETDATE(),		-- CreatedDate - datetime
     NULL,			-- UpdatedDate - datetime
     NULL,			-- InactiveDate - datetime
     NULL			-- CustomProducts - varchar(150)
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