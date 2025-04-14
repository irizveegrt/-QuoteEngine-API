/*

Script created by SQL Compare version 14.10.9.22680 from Red Gate Software Ltd at 4/9/2025 8:25:03 AM

*/
USE Quoting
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
PRINT N'Creating [Serviceability].[ConnectBaseProductCombinationMapping]'
GO
CREATE TABLE [Serviceability].[ConnectBaseProductCombinationMapping]
(
[ConnectBaseProductMappingID] [int] NOT NULL IDENTITY(1, 1),
[ProviderMappingID] [int] NOT NULL,
[ProductCombinationID] [int] NOT NULL,
[EbondedCarrier] [bit] NOT NULL CONSTRAINT [DF_ConnectBaseProductCombinationMapping_EbondedCarrier] DEFAULT ((0)),
[CustomProducts] [varchar] (150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[CreatedDate] [DateTime] NOT NULL,
[CreatedBy] [int] NULL,
[UpdatedDate] [DateTime] NULL,
[UpdatedBy] [int] NULL,
[InactiveDate] [DateTime] NULL
)
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Creating primary key [PK_ConnectBaseProductCombinationMapping] on [Serviceability].[ConnectBaseProductCombinationMapping]'
GO
ALTER TABLE [Serviceability].[ConnectBaseProductCombinationMapping] ADD CONSTRAINT [PK_ConnectBaseProductCombinationMapping] PRIMARY KEY CLUSTERED ([ConnectBaseProductMappingID])
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Adding foreign keys to [Serviceability].[ConnectBaseProductCombinationMapping]'
GO
ALTER TABLE [Serviceability].[ConnectBaseProductCombinationMapping] ADD CONSTRAINT [FK_ConnectBaseProductCombinationMapping_ConnectBaseProviderProductMapping] FOREIGN KEY ([ProviderMappingID]) REFERENCES [Serviceability].[ConnectBaseProviderProductMapping] ([ProviderMappingID])
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
ALTER TABLE [Serviceability].[ConnectBaseProductCombinationMapping] ADD CONSTRAINT [FK_ConnectBaseProductCombinationMapping_ProductCombinations] FOREIGN KEY ([ProductCombinationID]) REFERENCES [Serviceability].[ProductCombinations] ([ProductCombinationID])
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
