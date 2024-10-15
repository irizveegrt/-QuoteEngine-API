/*

Script created by SQL Compare version 14.10.9.22680 from Red Gate Software Ltd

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
PRINT N'Creating [Serviceability].[SaveConnectBaseResponses]'
GO

CREATE OR ALTER PROCEDURE [Serviceability].[SaveConnectBaseResponses](
    @SessionID BIGINT = 0,
    @NetworkIntelligenceResponseDetails [Serviceability].[NetworkIntelligence] READONLY,
    @BuildingSilverResponseDetails [Serviceability].[BuildingSilver] READONLY,
    @MachineName VARCHAR(100) = NULL,
    @AppCorrelationID VARCHAR(100) = 'SaveConnectBaseResponses',
    @ApplicationName VARCHAR(100) = NULL,
    @ErrInfo VARCHAR(MAX) = NULL OUTPUT,
    @ReturnCode INT = 0 OUTPUT
)
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		10/11/2024			        JBromley		  Quoting Middleware
----
USE [Quoting]
GO

*********************************************************************************/

BEGIN
    SET NOCOUNT ON;
    DECLARE @NetworkIntelligenceErrInfo VARCHAR(MAX);
    DECLARE @BuildingSilverErrInfo VARCHAR(MAX);
    DECLARE @NetworkIntelligenceReturnCode INT;
    DECLARE @BuildingSilverReturnCode INT;

    BEGIN TRY
        -- Call SaveNetworkIntelligenceResponse
        EXEC [Serviceability].[SaveNetworkIntelligenceResponse]
            @SessionID = @SessionID,
            @ResponseDetails = @NetworkIntelligenceResponseDetails,
            @MachineName = @MachineName,
            @AppCorrelationID = @AppCorrelationID,
            @ApplicationName = @ApplicationName,
            @ErrInfo = @NetworkIntelligenceErrInfo OUTPUT,
            @ReturnCode = @NetworkIntelligenceReturnCode OUTPUT;

        -- Check for errors in SaveNetworkIntelligenceResponse
        IF @NetworkIntelligenceReturnCode <> 0
        BEGIN
            SET @ErrInfo = @NetworkIntelligenceErrInfo;
            SET @ReturnCode = @NetworkIntelligenceReturnCode;
            RETURN;
        END

        -- Call SaveBuildingSilverResponse
        EXEC [Serviceability].[SaveBuildingSilverResponse]
            @SessionID = @SessionID,
            @ResponseDetails = @BuildingSilverResponseDetails,
            @MachineName = @MachineName,
            @AppCorrelationID = @AppCorrelationID,
            @ApplicationName = @ApplicationName,
            @ErrInfo = @BuildingSilverErrInfo OUTPUT,
            @ReturnCode = @BuildingSilverReturnCode OUTPUT;

        -- Check for errors in SaveBuildingSilverResponse
        IF @BuildingSilverReturnCode <> 0
        BEGIN
            SET @ErrInfo = @BuildingSilverErrInfo;
            SET @ReturnCode = @BuildingSilverReturnCode;
            RETURN;
        END

        -- If both calls are successful
        SET @ReturnCode = 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK

        DECLARE @ErrCode VARCHAR(100) = CAST(ERROR_NUMBER() AS VARCHAR(100)),
                @ErrMessage VARCHAR(100) = CAST(ERROR_MESSAGE() AS VARCHAR(100)),
                @SourceProcess VARCHAR(250) = OBJECT_SCHEMA_NAME(@@PROCID) + '.' + OBJECT_NAME(@@PROCID) + '',
                @ErrSeverity VARCHAR(100) = CAST(ERROR_SEVERITY() AS VARCHAR),
                @ErrLine VARCHAR(10) = CAST(ERROR_LINE() AS VARCHAR),
                @ErrComment VARCHAR(1000), 
                @ErrDateTime DATETIME = CURRENT_TIMESTAMP;

        SET @ErrInfo = 'Failed while Executing ' + @SourceProcess + ISNULL(' line#' + CONVERT(VARCHAR, @ErrLine), '');
        SET @ApplicationName = ISNULL(@ApplicationName, 'Quoting');

        -- Add to ErrorLog
        EXEC Error.ErrorLogAdd 
            @SessionID = @SessionID,
            @ErrDateTime = @ErrDateTime,
            @ErrCode = @ErrCode,
            @ErrMessage = @ErrMessage,
            @SourceProcess = @SourceProcess,
            @AppCorrelationID = @AppCorrelationID,
            @MachineName = @MachineName,
            @ErrSeverity = @ErrSeverity,
            @ErrLine = @ErrLine,
            @ErrComment = @ErrComment,
            @ErrInfo = @ErrInfo OUTPUT;

        -- Return failure code
		SET @ReturnCode = -1;
    END CATCH
END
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
