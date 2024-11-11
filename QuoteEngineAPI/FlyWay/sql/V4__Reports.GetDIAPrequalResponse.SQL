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
PRINT N'Create OR Altering [Quote].[GetDIAPrequalResponse] SPROC'
GO
-- Alter procedure IE: create with parameters, headers and example


CREATE OR ALTER PROCEDURE [Reports].[GetDIAPrequalResponse]( 
	@SalesFoceQuoteID		VARCHAR(100), 
    @AppCorrelationID       VARCHAR(100) = 'Serviceability.Broadband',  
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0			6/16/2021	130860      Ilya			  Quoting Middleware
   2.0			11/6/2024	US#124615   LVardhave		  Replaced LEC - Column - VendorName to GraniteVendor
----
USE [Quoting]
GO

DECLARE	@return_value int,
		@ErrInfo varchar(max),
		@ReturnCode int

EXEC	@return_value = [Reports].[GetDIAPrequalResponse]
		@SalesFoceQuoteID = 'QR-188262',
		@ErrInfo = @ErrInfo OUTPUT,
		@ReturnCode = @ReturnCode OUTPUT

SELECT	@ErrInfo as N'@ErrInfo',
		@ReturnCode as N'@ReturnCode'

SELECT	'Return Value' = @return_value

GO


select * from quote.quoterequest
order by 1 desc

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY


Declare @QuoteRequestID INT = null
SELECT @QuoteRequestID = max(QuoteRequestID)
from Quote.QuoteRequest
where ExternalQuoteRequestNumber = @SalesFoceQuoteID

 IF @QuoteRequestID is not null
   BEGIN

SELECT @QuoteRequestID = max(QuoteRequestID)
from Quote.QuoteRequest
where ExternalQuoteRequestNumber = @SalesFoceQuoteID


select       qr.QuoteRequestID,
			qr.ExternalQuoteRequestNumber,
			qrl.QuoteRequestLocationID, 
			   qrs.QuoteRequestStatus,
			   qr.ExternalQuoteID A3QuoteID,
			   sr.Address1 StandardizedAddress,
			   sr.Address2 StandardizedAddress2,
			   sr.City StandardizedCity,
			   sr.State StandardizedState,
			   sr.ZipCode StandardizedZip,
			   qrs2.QuoteRequestStatus QuoteRecordStatus,			   
			   plp.RFQNumber,
			   plp.ProviderName,
			   plp.TermMonth,
			   plp.GraniteVendor LEC,
			   NULL ResaleIndicator,
			   plp.ProductSku,
			--   plp.ProductName,
			 --  plp.ProductClass,
			--   plp.ProductSubClass,
			   plp.ProductGroup,
			 --  plp.ProductSubGroup,
			--  plp.AmountType,
			--pr.DisplayDownloadSpeed,
			LEFT(pr.DisplayDownloadSpeed, charindex(' ', pr.DisplayDownloadSpeed) - 1) ProductSpeed,
			SUBSTRING(pr.DisplayDownloadSpeed, CHARINDEX(' ', pr.DisplayDownloadSpeed) +1, 20) ProductUnit, 
			pr.AccessType,
			plp.GraniteSpeed,
			plp.GraniteSpeedUnit,

			   plp.Total MRCTotal,
			   plp.Cost MRCCost,
			   plp2.Total NRCTotal,
			   plp2.Cost NRCCost,
			   isnull(PR2.Price,0) IpblockRate,
			   isnull(pr3.price,0) EquipmentRate,
			   case when qlp.IsSurcharge = 1 and qr.QuoteBusinessUnit <> 'Wholesale' then sm.SurchargePercentage * plp.Total  else null end Surcharge,
			   plp.GraniteNetworkStatus
		from Quote.QuoteRequest qr
		join Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		join Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID 	and plp.AmountType = 'MRC'
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp2 ON qlp.QuoteRequestLocationProductId = plp2.QuoteLocationProductID 	and plp2.AmountType = 'NRC'  and plp.ProviderName = plp2.ProviderName 
		LEFT JOIN InternalService.PIMResponse pr ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID and pr.ProductDetail1 = 'MONTHLY SERVICE'
		LEFT JOIN InternalService.PIMResponse pr2 ON plp.PartnerResponseLocationProductID = pr2.PartnerResponseLocationProductID and pr2.ProductDetail2 = 'IP BLOCK'
		LEFT JOIN InternalService.PIMResponse pr3 ON plp.PartnerResponseLocationProductID = pr3.PartnerResponseLocationProductID and pr3.ProductDetail1 = 'DEVICE'
		left join InternalService.SurchargeMatrix sm on qrl.state = sm.StateCode and sm.Product = 'Access'
		Where qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType in ('DIA', 'GSE','PIP')
		AND qr.CompanyID IS NULL

END
 ELSE 
   BEGIN
		SELECT @QuoteRequestID = max(QuoteRequestID)
		from Quote.QuoteRequest_bkup_02DEC23
		where ExternalQuoteRequestNumber = @SalesFoceQuoteID


		select       qr.QuoteRequestID,
					qr.ExternalQuoteRequestNumber,
					qrl.QuoteRequestLocationID, 
					   qrs.QuoteRequestStatus,
					   qr.ExternalQuoteID A3QuoteID,
					   sr.Address1 StandardizedAddress,
					   sr.Address2 StandardizedAddress2,
					   sr.City StandardizedCity,
					   sr.State StandardizedState,
					   sr.ZipCode StandardizedZip,
					   qrs2.QuoteRequestStatus QuoteRecordStatus,			   
					   plp.RFQNumber,
					   plp.ProviderName,
					   plp.TermMonth,
					   pr.VendorName LEC,
					   NULL ResaleIndicator,
					   plp.ProductSku,
					--   plp.ProductName,
					 --  plp.ProductClass,
					--   plp.ProductSubClass,
					   plp.ProductGroup,
					 --  plp.ProductSubGroup,
					--  plp.AmountType,
					--pr.DisplayDownloadSpeed,
					LEFT(pr.DisplayDownloadSpeed, charindex(' ', pr.DisplayDownloadSpeed) - 1) ProductSpeed,
					SUBSTRING(pr.DisplayDownloadSpeed, CHARINDEX(' ', pr.DisplayDownloadSpeed) +1, 20) ProductUnit, 
					pr.AccessType,
					plp.GraniteSpeed,
					plp.GraniteSpeedUnit,

					   plp.Total MRCTotal,
					   plp.Cost MRCCost,
					   plp2.Total NRCTotal,
					   plp2.Cost NRCCost,
					   isnull(PR2.Price,0) IpblockRate,
					   isnull(pr3.price,0) EquipmentRate,
					   case when qlp.IsSurcharge = 1 and qr.QuoteBusinessUnit <> 'Wholesale' then sm.SurchargePercentage * plp.Total  else null end Surcharge,
					   plp.GraniteNetworkStatus
				from Quote.QuoteRequest_bkup_02DEC23 qr
				join Quote.QuoteRequestLocation_bkup_02DEC23 qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
				join Quote.QuoteRequestLocationProduct_bkup_02DEC23 qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
				JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
				JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
				LEFT JOIN Addresses.StandardizationResponse_bkup_02DEC23 sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
				LEFT JOIN Serviceability.PartnerResponseLocationProductDetail_bkup_02DEC23 plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID 	and plp.AmountType = 'MRC'
				LEFT JOIN Serviceability.PartnerResponseLocationProductDetail_bkup_02DEC23 plp2 ON qlp.QuoteRequestLocationProductId = plp2.QuoteLocationProductID 	and plp2.AmountType = 'NRC'  and plp.ProviderName = plp2.ProviderName 
				LEFT JOIN InternalService.PIMResponse_bkup_02DEC23 pr ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID and pr.ProductDetail1 = 'MONTHLY SERVICE'
				LEFT JOIN InternalService.PIMResponse_bkup_02DEC23 pr2 ON plp.PartnerResponseLocationProductID = pr2.PartnerResponseLocationProductID and pr2.ProductDetail2 = 'IP BLOCK'
				LEFT JOIN InternalService.PIMResponse_bkup_02DEC23 pr3 ON plp.PartnerResponseLocationProductID = pr3.PartnerResponseLocationProductID and pr3.ProductDetail1 = 'DEVICE'
				left join InternalService.SurchargeMatrix sm on qrl.state = sm.StateCode and sm.Product = 'Access'
				Where qr.QuoteRequestID = @QuoteRequestID
				AND qlp.ProductType in ('DIA', 'GSE','PIP')

   END

	

	
	END TRY
BEGIN CATCH   
          --    IF @@TRANCOUNT > 0 ROLLBACK

              DECLARE @ErrCode VARCHAR(100) =  CAST(ERROR_NUMBER() AS VARCHAR(100)),
                     @ErrMessage VARCHAR(100) = CAST(ERROR_MESSAGE()AS VARCHAR(100)),
                     @SourceProcess VARCHAR(250) = OBJECT_SCHEMA_NAME(@@PROCID) + '.' + OBJECT_NAME(@@PROCID)  + '',
                     @ErrSeverity VARCHAR(100) = CAST(ERROR_SEVERITY() AS VARCHAR),
                     @ErrLine VARCHAR(10)= CAST(ERROR_LINE() AS VARCHAR),
                     @ErrComment VARCHAR(1000), 
                     @ErrDateTime DATETIME = CURRENT_TIMESTAMP  
         
              SET @ErrInfo = ' Failed while Executing '+@SourceProcess+ISNULL(' line#'+convert(varchar,@ErrLine),''); 
			--  SET @ApplicationName = IsNUll(@ApplicationName, 'Quoting') ;

              -- Add to ErrorLog
              EXEC Error.ErrorLogAdd 
                     @SessionID = 0    
                     ,@ErrDateTime = @ErrDateTime 
                     ,@ErrCode = @ErrCode
                     ,@ErrMessage = @ErrMessage
               --      ,@UserPartyID = @EmployeeID
                     ,@SourceProcess = @SourceProcess
                     ,@AppCorrelationID = @AppCorrelationID
               --      ,@MachineName = @MachineName          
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
