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
PRINT N'Create OR Altering [Cache].[GetApiResponseFromCache]'
GO
-- Alter procedure IE: create with parameters, headers and example


	
CREATE OR ALTER PROCEDURE [Cache].[GetApiResponseFromCache]( 
	@QuoteRequestLocationProductId INT, 	
	@VendorName             VARCHAR(100), 
	@SessionID              BIGINT = 0, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Cache.GetApiResponseFromCache',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  05/05/2025	US#132915	LVardhave		 Get API response from cache table.
   ----
*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY


	  DECLARE @TableName NVARCHAR(200);
      DECLARE @SqlStatement NVARCHAR(MAX);

	 SET @TableName = QUOTENAME('Cache') + '.' + QUOTENAME(@VendorName + 'ApiCache'); -- e.g. Cache.AttApiCache
	  
	 SET @SqlStatement = CONCAT(
		 	'WITH AddressToMap AS (
		     SELECT DISTINCT TOP 1 
			       SR.Address1,
			       SR.Address2,
				   SR.City,
				   SR.State,
				   SR.ZipCode,
				   SR.Country,
				   SR.CountryName,
				   SR.HouseNumber,
				   SR.StreetName,
				   SR.StreetSuffix,
				   SR.PreDirection,
				   SR.PostDirection,
				   SR.Suite,
				   SR.SuiteName,
				   SR.SuiteNumber,
				   SR.AddressExtras
			FROM Quote.QuoteRequestLocationProduct(nolock) QLP
			JOIN Quote.QuoteRequestLocation QRL(nolock) ON QRL.QuoteRequestLocationID = QLP.QuoteRequestLocationID AND QLP.QuoteRequestLocationProductId =', @QuoteRequestLocationProductId,' 
			JOIN Addresses.StandardizationResponse(nolock) SR ON sr.QuoteRequestLocationID = QRL.QuoteRequestLocationID	AND SR.IsValid = 1
		    )
			
			SELECT DISTINCT TOP 1 API.ApiResponse, API.CreateDate FROM ',@TableName,' API JOIN AddressToMap ATM ON
					ISNULL(API.Address1,'''')          = ISNULL(ATM.Address1,'''')		 AND          
					ISNULL(API.Address2,'''')          = ISNULL(ATM.Address2,'''')  	 AND
					ISNULL(API.City,'''')              = ISNULL(ATM.City,'''')			 AND
					ISNULL(API.State,'''')             = ISNULL(ATM.State,'''')			 AND
					ISNULL(API.ZipCode,'''')           = ISNULL(ATM.ZipCode,'''')		 AND
					ISNULL(API.Country,'''')           = ISNULL(ATM.Country,'''')		 AND
					ISNULL(API.CountryName,'''')       = ISNULL(ATM.CountryName,'''')	 AND
					ISNULL(API.HouseNumber,'''')       = ISNULL(ATM.HouseNumber,'''')	 AND
					ISNULL(API.StreetName,'''')        = ISNULL(ATM.StreetName,'''')	 AND
					ISNULL(API.StreetSuffix,'''')      = ISNULL(ATM.StreetSuffix,'''')	 AND
					ISNULL(API.PreDirection,'''')      = ISNULL(ATM.PreDirection,'''')	 AND
					ISNULL(API.PostDirection,'''')     = ISNULL(ATM.PostDirection,'''')	 AND
					ISNULL(API.Suite,'''')             = ISNULL(ATM.Suite,'''')			 AND
					ISNULL(API.SuiteName,'''')         = ISNULL(ATM.SuiteName,'''')		 AND
					ISNULL(API.SuiteNumber,'''')       = ISNULL(ATM.SuiteNumber,'''')    AND
					ISNULL(API.AddressExtras,'''')     = ISNULL(ATM.AddressExtras,'''')  AND API.InActive IS NULL
					ORDER BY API.CreateDate DESC')					

       EXEC sp_executesql @SqlStatement;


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
