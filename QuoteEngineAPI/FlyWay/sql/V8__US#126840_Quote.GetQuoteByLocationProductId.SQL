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
PRINT N'Create OR Altering [Quote].[GetQuoteByLocationProductId]'
GO
-- Alter procedure IE: create with parameters, headers and example


ALTER PROCEDURE [Quote].[GetQuoteByLocationProductId]( 
	@SessionID              BIGINT = 0,  
	@QuoteRequestLocationProductID		INT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Partners.GetPartnerRequestTypes',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  2/15/2022     130860      Ilya			  Quoting Middleware
   1.1		  7/01/2024				    JBromley		  Adding join with Partner Response to find Grid BB Tier from Building Silver
   1.2		  11/11/2024	US#126840   LVardave		  Added column ProductClass storing Grid Details.
----



*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		SELECT distinct qr.QuoteRequestID,
			   qr.ExternalQuoteID,
			   qr.ParentMacnum,
			   qr.QuoteRequestStatusID,
			   qrs.QuoteRequestStatus,
			   qr.QuoteCustomerName,
			   qr.QuoteContactName,
			   qr.QuoteContactNumber,
			   qr.QuoteContactEmail,
			   qr.QuoteBusinessUnit,
			   l.QuoteRequestLocationID,
			   l.LocationName,
			   l.LocationAddress,
			   l.City,
			   l.State,
			   l.ZipCode,
			   l.BuildingApt,
			   l.FloorSuite,
			   l.PhoneNumber,
			   sr.Address1 StandardizedAddress1,
			   sr.Address2 StandardizedAddress2,
			   sr.City StandardizedCity,
			   sr.State StandardizedState,
			   sr.ZipCode StandardizedZipCode,
			   p.QuoteRequestLocationProductId,
			   p.QuoteLocationProductStatusId,
			   qrs2.QuoteRequestStatus QuoteLocationProductStatus,
			   p.ProductFamily,
			   p.ProductType,
			   p.AccessType,
			   p.AccessType2,
			   p.DownloadCircuitSpeedinMbps,
			   p.UploadCircuitSpeedinMbps,	
			   p.DisplaySpeed,
			   p.IpType,
			   p.IpQuantity,
			   case when p.ProductBillingType in ('RENTAL','PURCHASED') then NULL Else p.Term end Term,

			   p.ProductDesc,
			   p.ProductBillingType,
			   p.ProductVendor,
			   p.ProductCodeDesc,
			   p.ProductDetail1,
			   p.RouterRequested,
			   p.RouterPartNumber,
			   p.RouterModel,
			   pl.GridLevelTier,
			   pl.ProductClass
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation l ON qr.QuoteRequestID = l.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct p ON l.QuoteRequestLocationID = p.QuoteRequestLocationID	
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON p.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail pl ON pl.QuoteLocationProductID = p.QuoteRequestLocationProductId
			AND pl.ApiIndicator = 'BuildingSilver'
		LEFT JOIN Addresses.StandardizationResponse sr ON l.QuoteRequestLocationID = sr.QuoteRequestLocationID 
		Where p.QuoteRequestLocationProductId = @QuoteRequestLocationProductID

												   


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
