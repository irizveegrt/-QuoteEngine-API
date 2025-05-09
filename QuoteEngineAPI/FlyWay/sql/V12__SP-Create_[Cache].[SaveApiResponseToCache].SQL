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
PRINT N'Create OR Altering [Cache].[SaveApiResponseToCache]'
GO
-- Alter procedure IE: create with parameters, headers and example


CREATE OR ALTER PROCEDURE [Cache].[SaveApiResponseToCache]( 
    @QuoteRequestLocationProductId  INT, 
	@ApiRequest				NVARCHAR(max) NULL,
	@ApiResponse			NVARCHAR(max) NULL,
	@VendorName				VARCHAR(100), 
	@SessionID              BIGINT = 0, 
    @MachineName			VARCHAR(100) = NULL,  
    @AppCorrelationID		VARCHAR(100) = '[Cache].[SaveApiResponseToCache]',  
    @ApplicationName		VARCHAR(100) = NULL,
    @ErrInfo				VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode				INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  05/05/2025	US#132915	LVardhave		 Save API response to cache table.
----

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY	   

	  DECLARE @TableName NVARCHAR(200);
      DECLARE @SqlStatement NVARCHAR(MAX);

	   SET @TableName = QUOTENAME('Cache') + '.' + QUOTENAME(@VendorName + 'ApiCache'); -- e.g. Cache.AttApiCache 


	   SET @SqlStatement = CONCAT('
        INSERT INTO ' , @TableName , '(
		                [StandardizationResponseId],
		                [QuoteRequestLocationProductID],
			 			[Address1],
			 			[Address2],
			 			[City] ,
			 			[State] ,
			 			[ZipCode],
			 			[Country] ,			 			
			 			[HouseNumber],
			 			[StreetName] ,
			 			[StreetSuffix],
						[Suite],
						[SuiteName],
						[SuiteNumber] ,
			 			[PreDirection],
			 			[PostDirection],
			 			[AddressExtras],
						[CountryName] ,
			 			[ApiRequest],
			 			[ApiResponse]
		                ) 
		SELECT          sr.StandardizationResponseId,',						   
						CAST(@QuoteRequestLocationProductId AS NVARCHAR(max)),',','
					    sr.Address1,
					    sr.Address2,
					    sr.City,
					    sr.State,
					    sr.ZipCode,
					    sr.Country,
					    sr.HouseNumber,
					    sr.StreetName,
					    sr.StreetSuffix,
						sr.Suite,
					    sr.SuiteName,
					    sr.SuiteNumber,
					    sr.PreDirection,
					    sr.PostDirection,						
					    sr.AddressExtras,
						sr.CountryName,',
					    '''',@ApiRequest,'''',',',
					    '''',@ApiResponse,'''',
		  ' FROM Quote.QuoteRequestLocationProduct(nolock) QLP
		  JOIN Quote.QuoteRequestLocation(nolock) QRL ON QRL.QuoteRequestLocationID = QLP.QuoteRequestLocationID
		  JOIN Addresses.StandardizationResponse(nolock) sr ON sr.QuoteRequestLocationID = QRL.QuoteRequestLocationID
		  WHERE QLP.QuoteRequestLocationProductId = ', CAST(@QuoteRequestLocationProductId AS NVARCHAR(max))) 
       

	      EXEC sp_executesql @SqlStatement	  
		  
	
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
