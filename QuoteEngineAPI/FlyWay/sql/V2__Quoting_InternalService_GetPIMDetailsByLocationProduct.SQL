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
PRINT N'Create OR Altering [Quote]. INSERT SPROC'
GO
-- Alter procedure IE: create with parameters, headers and example
USE [Quoting]
GO
/****** Object:  StoredProcedure [InternalService].[GetPIMDetailsByLocationProduct]    Script Date: 1/26/2025 11:23:21 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
-- Alter procedure IE: create with parameters, headers and example

ALTER  PROCEDURE [InternalService].[GetPIMDetailsByLocationProduct]( 
	@SessionID              BIGINT = 0,  
	@QuoteLocationProductID		INT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'InternalService.PIM',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  2/15/2022     130860      Ilya			  Quoting Middleware
   2.0		  7/15/2022     130860      Matina			  Edgeboot Bundle Broadband adding ProductDesc
   3.0		  10/12/2022			    JBromley		  Adding Country
   3.1		  06/24/2024			    JBromley		  Adding Quote Request Location Product Access Type Field
   4.0		  11/08/2024    Bug#126390  LVardave          Added function call - Serviceability.CheckPrequalStatus
   5.0	      01/15/2025    US#127292   LVardave          Added GridLevelTier column
   5.1	      01/28/2025    BUG#134961  JBromley          Updated Granite Product Alias for Grid Expansion
   5.2	      01/29/2025                LVardave          Handled Null GraniteVendor case passed to CheckPrequalStatus
----



*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		SELECT pl.[LocationName],
			   pl.PartnerResponseLocationProductID,
			   pl.QuoteLocationProductID				 
				,[ReadFlag]
				,[ProviderName]
				,[ProductName]
			  ,qr.[ProductType]
			  ,qr.AccessType
			  ,isnull(pl.[State], qrl.State) [State]
			  ,case when sr.Country = 'CA' then 'Canada' else 'US' end [Country]
				  ,isnull(qr.IpQuantity,0) A3IpQuantity
				  ,qr.IpType
				  ,case when qr.ProductBillingType in ('RENTAL','PURCHASED') then NULL Else qr.Term end term
				  ,qr.RouterRequested 
				  ,qr.RouterPartNumber
				  ,qr.RouterModel
				  ,qr.DownloadCircuitSpeedinMbps
				  ,qr.UploadCircuitSpeedinMbps
				  ,case when GraniteProductGroup = 'COAX'   then  1280.00 * 1024			-- 1000 to 1280 for Max 1.25GBPS	 = 1310720Kbps		
						when GraniteProductGroup <> 'COAX' and pl.DownloadSpeed = 0 then NULL
						when GraniteProductGroup <> 'COAX' and GraniteVendor <> 'ATT' and pl.DownloadSpeed/1024 < 300 then pl.DownloadSpeed * 1025
						when GraniteProductGroup <> 'COAX' and pl.DownloadSpeed/1024 = 940 then  1000.00 * 1024	
				        else pl.DownloadSpeed
				    end MaxDownloadSpeed
				   ,case when GraniteProductGroup = 'COAX' then  1280.00 * 1024			-- 1000 to 1280 for Max 1.25GBPS	 = 1310720Kbps							
						when GraniteProductGroup <> 'COAX' and pl.UploadSpeed = 0 then NULL
						when GraniteProductGroup <> 'COAX' and pl.UploadSpeed/1024 < 300 then pl.UploadSpeed * 1025
						when GraniteProductGroup <> 'COAX' and (pl.UploadSpeed/1024 = 940 or pl.UploadSpeed/1024 = 880) then  1000.00 * 1024	
				        else pl.UploadSpeed
				    end MaxUploadSpeed
				  ,qr.ProductFamily
				  ,qr.ProductServiceLevelTier
				  ,[GraniteProductFamily]
				  ,[GraniteProductType]
				  ,[GraniteProductDescription]
				  ,[GraniteProductGroup]
				  ,[GraniteProductDetail1] 
				  ,[GraniteProductDetail2]  
				  ,[GraniteProductDetail3] 
				  ,[GraniteAccessType]
				  ,[GraniteVendor]
				  ,[GraniteSpeed]
				  ,[GraniteSpeedUnit]
				  ,CASE WHEN UPPER(pl.ProductClass) = 'EXPANSION' AND UPPER(pl.ProviderName) = 'GRANITE TELECOMMUNICATIONS LLC' THEN 'Grid Expansion' ELSE pl.GraniteProductAlias END GraniteProductAlias
				  ,case when GraniteVendor = 'Windstream' then pl.ProductSubType else NULL  end GraniteMarket
				  , qr.ProductDesc
				  , pl.GridLevelTier
		FROM Serviceability.PartnerResponseLocationProductDetail pl 
		JOIN Quote.QuoteRequestLocationProduct qr ON qr.QuoteRequestLocationProductId = pl.QuoteLocationProductID
		join  Quote.QuoteRequestLocation qrl ON qr.QuoteRequestLocationID = qrl.QuoteRequestLocationID
		JOIN Addresses.StandardizationResponse sr ON qr.QuoteRequestLocationID = sr.QuoteRequestLocationID 
		Where pl.QuoteLocationProductID = @QuoteLocationProductID
		and Serviceability.CheckPrequalStatus(@QuoteLocationProductID, ISNULL(GraniteVendor,ProviderName)) = 'Pass'
		and pl.InactiveDate IS NULL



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
			  SET @ApplicationName = IsNUll(@ApplicationName, 'InternalService') ;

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
