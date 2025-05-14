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
<<<<<<<< HEAD:QuoteEngineAPI/FlyWay/sql/V33__[Serviceability].[GetConnectBaseMapping].sql
PRINT N'Creating [Serviceability].[GetConnectBaseMapping]'
GO
-- Alter procedure IE: create with parameters, headers and example


CREATE OR ALTER PROCEDURE [Serviceability].[GetConnectBaseMapping]( 
	@SessionID              BIGINT = 0,  
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Serviceability.Broadband',  
    @ApplicationName        VARCHAR(100) = NULL,
	@FetchAllRecords		BIT = 0, 
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0			6/16/2021	130860      Ilya			  Quoting Middleware
   2.0		    5/28/2024	US#102271   Loukik V		  Added columns - Notes, InactiveDate, ProviderMappingID
   3.0		    12/17/2024	Bug#130012  Loukik V		  Added column - EbondedCarrier
   4.0		    04/10/2025	US#144338   James B			  Modified Select block to match new Connect Base Table Design
   ----
USE [Broadband]
GO

DECLARE	@return_value int,
		@ErrInfo varchar(max),
		@ReturnCode int

EXEC	@return_value = [Serviceability].[GetConnectBaseMapping]
		@SessionID = 0,
		@ApplicationName = N'Serviceability.Broadband',
		@ErrInfo = @ErrInfo OUTPUT,
		@ReturnCode = @ReturnCode OUTPUT

SELECT	@ErrInfo as N'@ErrInfo',
		@ReturnCode as N'@ReturnCode'

SELECT	'Return Value' = @return_value

GO
========
PRINT N'Create OR Altering [Quote].[InternalService].[GetPIMDetailsForDIAUpdateQuote]'
GO
-- Alter procedure IE: create with parameters, headers and example

ALTER   PROCEDURE [InternalService].[GetPIMDetailsForDIAUpdateQuote]( 
    @QuoteLocationProductID     INT,
    @Vendor                     VARCHAR(100), 
	@Speed						NUMERIC(14, 6),
    @MachineName				VARCHAR(100) = NULL,  
    @AppCorrelationID			VARCHAR(100) = 'InternalService.PIMUpdate',  
    @ApplicationName			VARCHAR(100) = NULL,
    @ErrInfo					VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode					INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    	Author           Description
   ---------  ----------    ---------   	---------------  ------------------------------------
   1.0		  06/11/2024					JBromley		 Quoting middleware - bootstrap sproc to use for update quote details for DIA
   1.1		  03/11/2025					JBromley		 Adding Provider Name and fixing access type
   1.2        05/13/2025	Bug#148970		LVardhave		 Added logic to return GraniteSpeed in KBPS
----
>>>>>>>> SIT:QuoteEngineAPI/FlyWay/sql/V15__Bug#148970_Quoting_[InternalService].[GetPIMDetailsForDIAUpdateQuote].SQL

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY
<<<<<<<< HEAD:QuoteEngineAPI/FlyWay/sql/V33__[Serviceability].[GetConnectBaseMapping].sql

		SELECT 
			cbm.ProviderMappingID,
			cbp.ProviderName [ProviderName],
			pc.ConnectBaseProductName [ProductName],
			NULL [ProductTech],
			cbp.GraniteProvider,
			pc.GraniteProductGroup,
			pc.GraniteAccessType,
			cbm.CustomProducts,
			cbm.EbondedCarrier,
			cbp.Notes,
			cbp.InactiveDate [ProviderInactiveDate],
			cbm.InactiveDate [MappingInactiveDate],
			pc.InactiveDate [ProductInactiveDate]
		FROM Serviceability.ConnectBaseProviderProductMapping cbp
		JOIN Serviceability.ConnectBaseProductCombinationMapping cbm ON cbm.ProviderMappingID = cbp.ProviderMappingID
		JOIN Serviceability.ProductCombinations pc ON pc.ProductCombinationID = cbm.ProductCombinationID
		WHERE 
		(cbm.InactiveDate IS NULL AND cbp.InactiveDate IS NULL AND pc.InactiveDate IS NULL)
		OR @FetchAllRecords = 1
		ORDER BY cbm.EbondedCarrier DESC, pc.GraniteProductGroup, pc.GraniteAccessType, cbp.GraniteProvider, cbp.ProviderName
========
		SELECT 
			QuoteRequestLocationProductId [PartnerResponseLocationProductID],
			ProductDesc, 
			ProductServiceLevelTier, 
			Term * 12 [TermMonth], 
			IpQuantity [A3IpQuantity], 
			RouterRequested,
			RouterPartNumber, 
			AccessType [GraniteAccessType], 
			CASE WHEN CONVERT(FLOAT,@Speed) >= 1000 THEN ((CONVERT(FLOAT,@Speed))/1000) * 1024 * 1024
				                                    ELSE   CONVERT(FLOAT,@Speed) * 1024
				 END [GraniteSpeed],	
			'MRC' [AmountType], 
			@Vendor [GraniteVendor],
			@Vendor [ProviderName],
			't' [ReadFlag]
		FROM Quote.QuoteRequestLocationProduct
		WHERE QuoteRequestLocationProductId = @QuoteLocationProductID

		UNION ALL

		SELECT 
			QuoteRequestLocationProductId [PartnerResponseLocationProductID],
			ProductDesc, 
			ProductServiceLevelTier, 
			Term * 12 [TermMonth], 
			IpQuantity [A3IpQuantity], 
			RouterRequested,
			RouterPartNumber, 
			AccessType [GraniteAccessType], 
			CASE WHEN CONVERT(FLOAT,@Speed) >= 1000 THEN ((CONVERT(FLOAT,@Speed))/1000) * 1024 * 1024
				                                    ELSE   CONVERT(FLOAT,@Speed) * 1024
				 END [GraniteSpeed],
			'NRC' [AmountType], 
			@Vendor [GraniteVendor],
			@Vendor [ProviderName],
			't' [ReadFlag]
		FROM Quote.QuoteRequestLocationProduct
		WHERE QuoteRequestLocationProductId = @QuoteLocationProductID

		SELECT IPBlock, Rate, Cost
		FROM [InternalService].[DIAIpBlockMappedRate]
		Where InactiveDate IS NULL
	   
>>>>>>>> SIT:QuoteEngineAPI/FlyWay/sql/V15__Bug#148970_Quoting_[InternalService].[GetPIMDetailsForDIAUpdateQuote].SQL
	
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
<<<<<<<< HEAD:QuoteEngineAPI/FlyWay/sql/V33__[Serviceability].[GetConnectBaseMapping].sql
                     @SessionID = @SessionID    
                     ,@ErrDateTime = @ErrDateTime 
========
                     --@SessionID = @SessionID    
                     @ErrDateTime = @ErrDateTime 
>>>>>>>> SIT:QuoteEngineAPI/FlyWay/sql/V15__Bug#148970_Quoting_[InternalService].[GetPIMDetailsForDIAUpdateQuote].SQL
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
