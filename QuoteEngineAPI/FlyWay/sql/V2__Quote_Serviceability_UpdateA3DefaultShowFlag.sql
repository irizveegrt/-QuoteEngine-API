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
PRINT N'Create OR Altering [Quote].[Serviceability].[UpdateA3DefaultShowFlag] SPROC'
GO
-- Alter procedure IE: create with parameters, headers and example

ALTER           PROCEDURE [Serviceability].[UpdateA3DefaultShowFlag]( 
	@SessionID              BIGINT = 0,  
	@PartnerResponseLocationProductIDs	dbo.IDs READONLY, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Serviceability',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  3/7/2022	   130860      Ilya			  Quoting Middleware
   2.0		  7/21/2023    130860      Matina		  QE Sprint 37: Include EdgeBoot Bundle proc execution 
   3.0		  8/01/2024    113996      JBromley		  Added additional update statement to set all other non prefered product read flags to false
   4.0		  10/29/2024   Bug-125234  JBromley		  Removed call to [Serviceability].[UpdateInActivePIMResponseByLocationProduct] SP.
----

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

	  Declare @QuoteRequestLocationProductID int
		select top 1 @QuoteRequestLocationProductID = QuoteLocationProductID 
		from InternalService.PIMResponse pr 
		join @PartnerResponseLocationProductIDs i on pr.PartnerResponseLocationProductID = i.ID

		-- Set True for Prefered product
		update lp
		set lp.ReadFlag = 't'
		from Serviceability.PartnerResponseLocationProductDetail lp
		join @PartnerResponseLocationProductIDs i on lp.PartnerResponseLocationProductID = i.ID

		-- Set False for non-prefered (IE Grid is set to true initially from Building Silver but may fail PIM)
		UPDATE plp
		SET plp.ReadFlag = 'f'
		FROM Serviceability.PartnerResponseLocationProductDetail plp
		WHERE plp.QuoteLocationProductID = @QuoteRequestLocationProductID
		AND NOT EXISTS (
			SELECT 1
			FROM @PartnerResponseLocationProductIDs i
			WHERE plp.PartnerResponseLocationProductID = i.ID
		)

END TRY

BEGIN CATCH   
              IF @@TRANCOUNT > 0 ROLLBACK

              DECLARE @ErrCode VARCHAR(100) =  CAST(ERROR_NUMBER() AS VARCHAR(100)),
                     @ErrMessage VARCHAR(100) = CAST(ERROR_MESSAGE()AS VARCHAR(100)),
                     @SourceProcess VARCHAR(250) = OBJECT_SCHEMA_NAME(@@PROCID) + '.' + OBJECT_NAME(@@PROCID)  + '',
                     @ErrSeverity VARCHAR(100) = CAST(ERROR_SEVERITY() AS VARCHAR),
                     @ErrLine VARCHAR(10)= CAST(ERROR_LINE() AS VARCHAR),
                     @ErrComment VARCHAR(1000), 
                     @ErrDateTime DATETIME = CURRENT_TIMESTAMP  
         
              SET @ErrInfo = ' Failed while Executing '+@SourceProcess+ISNULL(' line#'+convert(varchar,@ErrLine),''); 
			  SET @ApplicationName = IsNUll(@ApplicationName, 'Quoting') ;

              -- Add to ErrorLog
              EXEC Error.ErrorLogAdd 
                     @SessionID = @SessionID    
                     ,@ErrDateTime = @ErrDateTime 
                     ,@ErrCode = @ErrCode
                     ,@ErrMessage = @ErrMessage
               --      ,@UserPartyID = @EmployeeID
                     ,@SourceProcess = @SourceProcess
                     ,@AppCorrelationID = @AppCorrelationID
                     ,@MachineName = @MachineName          
                     ,@ErrSeverity = @ErrSeverity
                     ,@ErrLine = @ErrLine
                     ,@ErrComment = @ErrComment
					,@ErrInfo = @ErrInfo OUTPUT                   
				--	,@SendMail = 0      
				 -- ,@ApplicationName = @ApplicationName                          
					    
              
              -- Return failure code     
              SET @ReturnCode      = -1                   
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
