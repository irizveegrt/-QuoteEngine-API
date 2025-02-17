/*

Script created by SQL Compare version 14.10.9.22680 from Red Gate Software Ltd at 2/17/2025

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
PRINT N'Altering [InternalService].[GetPIMDetailsForUpdateQuote]'
GO


CREATE OR ALTER   PROCEDURE [InternalService].[GetPIMDetailsForUpdateQuote]( 
    @QuoteLocationProductID     INT,
    @Vendor                     VARCHAR(100),  
    @MachineName				VARCHAR(100) = NULL,  
    @AppCorrelationID			VARCHAR(100) = 'InternalService.PIMUpdate',  
    @ApplicationName			VARCHAR(100) = NULL,
    @ErrInfo					VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode					INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  05/14/2024				JBromley		 Quoting middleware - bootstrap sproc to use fro update quote details for BB
   1.0.1	  08/26/2024				JBromley		 Using the Granite Provider from the ConnectBase table instead of Provider
   1.0.2	  08/27/2024				JBromley		 Revert IP Quanity Logic
   1.0.3	  09/04/2024	US#118244	LVardhave		 Added condition for 'Walmart Tenant Access'.
   1.0.4	  09/23/2024	Bug#120788	LVardhave		 Added column ProductAlias
   1.0.5      10/18/2024                LVardhave        Added condition 'Walmart Access'
   1.0.6	  01/06/2025	Bug#128620	JBromley		 Removed Where clause that checked the submitted quote preferred product types (access types)
   1.0.7	  02/17/2025	Bug#139126	JBromley		 Updated Product Alias to handle case when ATT is requested with Fiber
----

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY
		SELECT DISTINCT 
            qlp.QuoteRequestLocationProductId [QuoteLocationProductID],
            qlp.ProductDesc,
            qlp.ProductType,
            qlp.ProductFamily,
            qlp.IpType,
            CASE WHEN qlp.IpType <> 'Static' THEN 0 ELSE qlp.IpQuantity END IpQuantity,
            qlp.Term,
            sr.State,
            case when sr.Country = 'CA' then 'Canada' else 'US' end [Country],
            sr.ZipCode,
			CASE WHEN UPPER(@Vendor) LIKE '%WALMART%' THEN 'Walmart Access' ELSE '' END ProviderName,
            cb.GraniteProvider [GraniteVendor],            
            cb.ProductName,
            cb.GraniteProductGroup,
            cb.GraniteAccessType,
            qr.QuoteBusinessUnit,
            qr.CurrencyType,
			(CASE 
				WHEN UPPER(@Vendor) LIKE '%WALMART%' THEN 'Tenant Broadband Access'
				WHEN UPPER(@Vendor) = 'ATT' AND UPPER(qlp.AccessType) = 'FIBER' THEN 'FTTB'
				ELSE ''
			 END) ProductAlias
        FROM Quote.QuoteRequestLocationProduct qlp 
        JOIN Quote.QuoteRequestLocation qrl ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
        JOIN Addresses.StandardizationResponse sr ON sr.QuoteRequestLocationID = qrl.QuoteRequestLocationID
        JOIN Serviceability.ConnectBaseProviderProductMapping cb ON (CASE WHEN UPPER(@Vendor) LIKE '%WALMART%' 
																	           THEN UPPER(cb.ProviderName)
																	           ELSE UPPER(cb.GraniteProvider)
																   	 END) LIKE '%' + UPPER(@Vendor) + '%'
        INNER JOIN Quote.QuoteRequest qr ON qr.QuoteRequestID = qrl.QuoteRequestID
        WHERE qlp.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND cb.InactiveDate IS NULL
	   
	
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
                     @SessionID = 0    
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
				  --,@ApplicationName = @ApplicationName                          
					    
              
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
