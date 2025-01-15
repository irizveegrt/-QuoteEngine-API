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
PRINT N'Create OR Altering [Quote]. INSERT Quote.UpdateQuoteLocationProductStatus'
GO
-- Alter procedure IE: create with parameters, headers and example


CREATE OR ALTER PROCEDURE [Quote].[UpdateQuoteLocationProductStatus]( 
	@SessionID              BIGINT = 0,  
	@QuoteRequestLocationProductID			INT, 
	@QuoteRequestStatus		VARCHAR(100), 
	@EbondedCarrierFailed   INT = 0,  
	@EbondedCarrierFailedVendorName VARCHAR(100) = NULL,  
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'QuoteRequest',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  3/7/2022    130860      Ilya			  Quoting Middleware
   2.0		  1/13/2025   130818      LVardhave	      Added EbondedCarrierFailed logic
----

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

	Declare @QuoteRequestStatusID As int;
	Set @QuoteRequestStatusID = (select QuoteRequestStatusID from [Quote].[QuoteRequestStatus] where QuoteRequestStatus = @QuoteRequestStatus and QuoteRequestStatusTypeID = 2)

		update Quote.QuoteRequestLocationProduct
		set QuoteLocationProductStatusId = @QuoteRequestStatusID
		where QuoteRequestLocationProductId = @QuoteRequestLocationProductID

		insert into Quote.QuoteRequestLocationProductStatusHistory (QuoteRequestLocationProductID, QuoteRequestStatusID)
		values (@QuoteRequestLocationProductID, @QuoteRequestStatusID)

		IF(@EbondedCarrierFailed = 1 AND ISNULL(@EbondedCarrierFailedVendorName,'') <> '')
		BEGIN
		  INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																						  ,[Npanxx]
																						  ,[Address]
																						  ,[City]
																						  ,[State]
																						  ,[Zip]
																						  ,[ReadFlag]
																						  ,[LocationServiceStatus]
																						  ,[ProviderName]
																						  ,[ProductName]																						
																						  ,[ProductType]	
																						  ,ProductClass
																						  ,[GraniteProductFamily]
																						  ,[GraniteProductType]
																						  ,[GraniteProductDescription]
																						  ,[GraniteProductDetail1]
																						  ,[GraniteProductDetail2]
																						  ,[GraniteProductDetail3]
																						  ,[GraniteProductGroup]
																						  ,[GraniteAccessType]
																						  ,[GraniteVendor]
																						  ,[GraniteSpeed]
																						  ,[GraniteSpeedUnit]
																						  ,[Notes]
																						  ,[CreatedDate]
																						  ,[PrequalResults]
																						  ,[PrequalStatus]
																						  ,[Latitude]
																						  ,[Longitude]
																						  ,[BuildingClli]
																						  ,[Lata]
																						  ,[BuildingCategory]
																						  ,[MsaName]
																						  ,[NetworkBuildStatus]
																						  ,[BuildingSilverUniqueKey]
																						  ,[BuildingSilverLocationID]
																						  ,[BuildingName]
																						  ,ApiIndicator
																						  ,GridLevelTier
																						  ,PrequalFailInd
																						  )

		  SELECT TOP 1																	  QuoteLocationProductID																				
																						  ,[Npanxx]
																						  ,[Address]
																						  ,[City]
																						  ,[State]
																						  ,[Zip]
																						  ,isnull(ReadFlag,'f') 
																						  ,[LocationServiceStatus]
																						  ,[ProviderName]
																						  ,[ProductName]																						
																						  ,[ProductType]	
																						  ,ProductClass
																						  ,[GraniteProductFamily]
																						  ,[GraniteProductType]
																						  ,[GraniteProductDescription]
																						  ,[GraniteProductDetail1]
																						  ,[GraniteProductDetail2]
																						  ,[GraniteProductDetail3]
																						  ,[GraniteProductGroup]
																						  ,[GraniteAccessType]
																						  ,[GraniteVendor]
																						  ,[GraniteSpeed]
																						  ,[GraniteSpeedUnit]
																						  ,'Ebonded Carrier Call Failed - ' + ISNULL(@EbondedCarrierFailedVendorName,'')
																						  ,GETDATE() -- CreateDate
																						  ,[PrequalResults]
																						  ,'Fail'    -- [PrequalStatus]
																						  ,[Latitude]
																						  ,[Longitude]
																						  ,[BuildingClli]
																						  ,[Lata]
																						  ,[BuildingCategory]
																						  ,[MsaName]
																						  ,[NetworkBuildStatus]
																						  ,[BuildingSilverUniqueKey]
																						  ,[BuildingSilverLocationID]
																						  ,[BuildingName]
																						  ,GraniteVendor --ApiIndicator 
																						  ,GridLevelTier
																						  ,1            --PrequalFailInd
		  FROM Serviceability.PartnerResponseLocationProductDetail WHERE 
		  QuoteLocationProductID = @QuoteRequestLocationProductID AND ApiIndicator in ('NetworkIntelligence','BuildingSilver') AND GraniteVendor IS NOT NULL AND GraniteVendor = ISNULL(@EbondedCarrierFailedVendorName,'')

		END
		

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
