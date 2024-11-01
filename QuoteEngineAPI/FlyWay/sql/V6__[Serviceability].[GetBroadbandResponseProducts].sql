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
PRINT N'Altering [Serviceability].[GetBroadbandResponseProducts]'
GO





CREATE OR ALTER   PROCEDURE [Serviceability].[GetBroadbandResponseProducts]( 
	@SessionID              BIGINT = 0,  
	@QuoteRequestLocationProductID  INT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Serviceability.Broadband',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0			6/16/2021	130860      Ilya			  Quoting Middleware
   2.0			8/16/2021	130860      Matina			  Exclude BBIsAdditionalSpeed that are the additioanl speed than eligible speed and it is marked as 1
   3.0			11/01/2024	BUG#126199  JBromley		  Add Product Alias for futher Fiber filtering
----
USE [Quoting]
GO

DECLARE	@return_value int,
		@ErrInfo varchar(max),
		@ReturnCode int

EXEC	@return_value = [Serviceability].[GetBroadbandResponseProducts]
		@SessionID = 0,
		@QuoteRequestLocationProductID = 48773,
		@ApplicationName = N'QuotingAPI',
		@ErrInfo = @ErrInfo OUTPUT,
		@ReturnCode = @ReturnCode OUTPUT

SELECT	@ErrInfo as N'@ErrInfo',
		@ReturnCode as N'@ReturnCode'

SELECT	'Return Value' = @return_value

GO

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY


		SELECT distinct
			   p.PartnerResponseLocationProductID,
			   qrl.AccessType PerferredProduct1,
			   qrl.AccessType2 PerferredProduct2,
			   qrl.DownloadCircuitSpeedinMbps RequestedDownloadSpeed,
			   qrl.UploadCircuitSpeedinMbps RequestedUploadSpeed,
			   pr.VendorName,
			   pr.ProductGroup,
			   pr.AccessType,
			   pr.DownloadSpeedInKbps,
			   pr.UploadSpeedInKbps,
			   pr.Price,
			   pr.ProductAlias
		FROM Serviceability.PartnerResponseLocationProductDetail p
		join Quote.QuoteRequestLocationProduct qrl ON qrl.QuoteRequestLocationProductId = p.QuoteLocationProductID
		JOIN InternalService.PIMResponse pr ON p.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID
		Where qrl.QuoteRequestLocationProductID = @QuoteRequestLocationProductID
		and isnull(pr.ProductDetail2,pr.ProductDetail1) = 'Monthly Service'
		and pr.PimProductPricingID IS NOT NULL
		and p.PrequalStatus = 'Pass'
		and pr.BBIsAdditionalSpeed = 0 
		order by VendorName
		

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
