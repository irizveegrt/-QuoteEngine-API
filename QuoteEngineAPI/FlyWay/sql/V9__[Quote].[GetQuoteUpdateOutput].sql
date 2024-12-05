/*
Run this script on:

        sitsqlquoting.Quoting    -  This database will be modified

to synchronize it with:

        Devsqlquoting.Quoting

You are recommended to back up your database before running this script

Script created by SQL Compare version 14.10.9.22680 from Red Gate Software Ltd at 12/5/2024 10:52:11 AM

*/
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
PRINT N'Altering [Quote].[GetQuoteUpdateOutput]'
GO
ALTER       PROCEDURE [Quote].[GetQuoteUpdateOutput]( 
	@QuoteRequestID			INT,
    @AppCorrelationID       VARCHAR(100) = 'QuoteUpdateutput',  
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  7/08/2024					Jbromley		  Quoting Middleware
   1.0.3	  09/23/2024	Bug#120788	LVardhave		  Updated Vendor Logic for BB
   1.0.4      10/18/2024                LVardhave         Updated Walmart Tenant Access to Walmart Access
   1.0.5      11/11/2024                LVardhave         Added column AddressValidation in output
   1.1.5      12/05/2024    Bug#128224  JBromley		  Updated DIA Block to not return extra records
----


*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

	SELECT * FROM(
		SELECT  DISTINCT qr.QuoteRequestID,
			qr.Environment,
			qrs.QuoteRequestStatus,
			qr.CompanyID,
			qr.ExternalQuoteID,
			qrl.QuoteRequestLocationID,
			sr.Address1 StandardizedAddress,
			sr.Address2 StandardizedAddress2,
			sr.City StandardizedCity,
			sr.State StandardizedState,
			sr.ZipCode StandardizedZip,
			sr.ExternalAddressKey MelissaDataAddressKey,
			qlp.ExternalQuoteLocationProductID graniteQuoteLocationProductID,
			qlp.QuoteRequestLocationProductId,
			qrs2.QuoteRequestStatus QuoteRecordStatus,
			CASE WHEN (pr.RowError IS NULL OR pr.RowError ='') AND qrs2.QuoteRequestStatus <> 'CompletedPIM' THEN qrs2.QuoteRequestStatus ELSE pr.RowError END  RecordErrorInfo,
			't' ReadFlag,
			'' [RFQNumber], 
			pr.PimProductPricingID,
			CASE WHEN pr.ProductCodeDesc IN ('Advanced Monitoring - Access', 'edgeboot') OR pr.ProductCodeDesc LIKE 'Managed Network Services%' THEN cr.CostItemID
				ELSE NULL
			END [CMSCostItemID], 
			pr.ProductFamily,
			pr.ProductType,
			pr.AccessType,
			pr.ProductDesc,
			pr.ProductGroup,
			pr.VendorName, 
			pr.Frequency,
			CASE WHEN pr.ProductCodeDesc LIKE 'Managed Network Services%' OR pr.ProductCodeDesc = 'edgeboot' THEN cr.Cost
				ELSE pr.MappedCost
			END Cost,
			pr.Price Rate,
			CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				ELSE qr.CurrencyType
			END CurrencyType,
			pr.ProductDetail1,
			pr.ProductDetail2,
			pr.ProductDetail3,
			case when pr.ProductCode = 'edgeboot-Port' then 'PORTMRC' 
			ELSE    ISNULL(ISNULL(pr.ProductDetail2, pr.ProductDetail1),'Monthly Service') END ProductRateType, 
			CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			pr.IpQuantity,
			pr.ContractTerm,	 
			NULL Market,
			pr.MCU_Utilities_ID,
			'' CarrierAddress,
			'' CarrierCity,
			'' CarrierState,
			'' CarrierZip,
			'' BuildingStatus, 
			'' PrequalResults,
			'' PrequalStatus,
			'' PartnerStatus,
			'' PartnerStatusCode,
			NULL ServiceabilityID, 
			'' [houseNumber]
			,'' [houseNumberSuffix]
			,'' [streetPrefix]
			,'' [streetName]
			,'' [streetSuffix]
			,'' [Thoroughfare]
			,'' [unitType]
			,'' [unitValue]
			,'' [elevationType]
			,'' [elevationValue]
			,'' [structureType]
			,'' [structureValue]
			,'' [rangeStartNumber]
			,'' [rangeEndNumber]
			,'' [rangeSideType]
			,sr.HouseNumber [AddressHouseNumber]
			,sr.StreetName [AddressStreetName]
			,sr.StreetSuffix [AddressStreetSuffix]
			,sr.Suite [AddressSuite]
			,sr.SuiteName [AddressSuiteName]
			,sr.SuiteNumber [AddressSuiteNumber]
			,sr.PreDirection [AddressPreDirection]
			,sr.PostDirection [AddressPostDirection]
			,sr.AddressExtras [AddressExtras]
			,sr.ErrorMessage [ErrorCode]
			,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGrouping
			,RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID   ORDER BY pr.createddate DESC) Rank1
			,CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargePercentage ELSE NULL END SurchargePercentage
			,CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			,NULL CarrierMaxDownloadSpeed
			,NULL CarrierMaxUploadSpeed
			,NULL [BuildingName]
			,NULL[CMSVendorTerm]
			,qr.AddressValidation
	FROM Quote.QuoteRequest qr
	JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
	JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
	JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
	JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
	LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
	LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductId AND pr.PartnerResponseLocationProductID IS NULL
	INNER JOIN Serviceability.PartnerResponseLocationProductDetail plp ON plp.QuoteLocationProductID = pr.QuoteLocationProductId AND plp.RFQNumber IS NULL
	LEFT JOIN InternalService.CMSResponse cr ON pr.PIMResponseId = cr.PIMResponseId
	LEFT JOIN InternalService.SurchargeMatrix sm ON qrl.state = sm.StateCode AND sm.Product = 'Access'
	WHERE qr.QuoteRequestID = @QuoteRequestID
	AND qlp.ProductType IN ('GSE','PIP','DIA'))a
	WHERE a.rank1 = 1

	UNION ALL

	SELECT DISTINCT qr.QuoteRequestID,
			   qr.Environment,
			   qrs.QuoteRequestStatus,
			   qr.CompanyID,
			   qr.ExternalQuoteID,
			   qrl.QuoteRequestLocationID,
			   sr.Address1 StandardizedAddress,
			   sr.Address2 StandardizedAddress2,
			   sr.City StandardizedCity,
			   sr.State StandardizedState,
			   sr.ZipCode StandardizedZip,
			   sr.ExternalAddressKey MelissaDataAddressKey,
			   qlp.ExternalQuoteLocationProductID graniteQuoteLocationProductID,
			   qlp.QuoteRequestLocationProductId,
			   qrs2.QuoteRequestStatus QuoteRecordStatus,
			   CASE WHEN (pr.RowError IS NULL OR pr.RowError ='') AND qrs2.QuoteRequestStatus <> 'CompletedPIM' THEN qrs2.QuoteRequestStatus ELSE pr.RowError END  RecordErrorInfo,
			   't' ReadFlag,
			   '' RFQNumber, 
			   pr.PimProductPricingID,
			   cr.CostItemID [CMSCostItemID], 
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   CASE WHEN pr.VendorName = 'ATT' AND pr.ProductAlias = 'FTTB' THEN pr.ProductGroup + '-' + pr.ProductAlias ELSE pr.ProductGroup END ProductGroup,
			   CASE WHEN pr.ProductAlias = 'Tenant Broadband Access' THEN 'Walmart Access' ELSE pr.VendorName END 'VendorName',
			   pr.Frequency,
			   ISNULL(cr.Cost,0) Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN pr.ProductDesc = 'EMULATED POTS' AND pr.ProductDetail2 = 'Monthly Service' THEN 'VOICE'
			        when pr.ProductCode = 'edgeboot-Port' then 'PORTMRC' 
			   ELSE ISNULL(ISNULL(pr.ProductDetail2, pr.ProductDetail1),'Monthly Service') 
			   END ProductRateType,
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,	
			   (CASE WHEN pr.Market ='N/A' THEN NULL ELSE pr.Market End) Market, 
			   pr.MCU_Utilities_ID,
			   '' [CarrierAddress],
			   '' [CarrierCity],
			   '' [CarrierState],
			   '' [CarrierZip],
			   '' [BuildingStatus], 
			   '' [PrequalResults],
			   '' [PrequalStatus],
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   '' [houseNumber]
			  ,'' [houseNumberSuffix]
			  ,'' [streetPrefix]
			  ,'' [streetName]
			  ,'' [streetSuffix]
			  ,'' [Thoroughfare]
			  ,'' [unitType]
			  ,'' [unitValue]
			  ,'' [elevationType]
			  ,'' [elevationValue]
			  ,'' [structureType]
			  ,'' [structureValue]
			  ,'' [rangeStartNumber]
			  ,'' [rangeEndNumber]
			  ,'' [rangeSideType]
			  ,sr.HouseNumber [AddressHouseNumber]
			  ,sr.StreetName [AddressStreetName]
			  ,sr.StreetSuffix [AddressStreetSuffix]
			  ,sr.Suite [AddressSuite]
			  ,sr.SuiteName [AddressSuiteName]
			  ,sr.SuiteNumber [AddressSuiteNumber]
			  ,sr.PreDirection [AddressPreDirection]
			  ,sr.PostDirection [AddressPostDirection]
			  ,sr.AddressExtras [AddressExtras]
			  ,sr.ErrorMessage [ErrorCode]
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName, ISNULL(Pr.ProductAlias,'N/A') ) ProductGroupingID
			  ,NULL
			  ,CASE WHEN qlp.IsSurcharge = 1  AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargePercentage ELSE NULL END SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,'' [DownloadSpeed]
			  ,'' [UploadSpeed]
			  ,'' [BuildingName]
			  ,cr.Term [CMSVendorTerm]
			  ,qr.AddressValidation
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductId and pr.IsActive = 1 AND pr.PartnerResponseLocationProductID IS NULL
		LEFT JOIN InternalService.CMSResponse cr ON pr.PIMResponseId = cr.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qrl.state = sm.StateCode 
			AND sm.Product = (CASE WHEN pr.ProductFamily ='Access' THEN 'Access' 
								ELSE 'Broadband' END)
			AND pr.VendorName =(CASE WHEN pr.ProductFamily ='Access'  THEN pr.VendorName ELSE sm.VendorName END)
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('Broadband','Grid')
	    AND (pr.VendorName IS NOT NULL OR qrs2.QuoteRequestStatus <> 'CompletedPIM')

		GROUP BY qr.QuoteRequestID,
			   qr.Environment,
			   qrs.QuoteRequestStatus,
			   qr.CompanyID,
			   qr.ExternalQuoteID ,
			   qr.QuoteBusinessUnit,
			   qrl.QuoteRequestLocationID,
			   sr.Address1 ,
			   sr.Address2 ,
			   sr.City ,
			   sr.State ,
			   sr.ZipCode ,
			   sr.ExternalAddressKey ,
			   qlp.ExternalQuoteLocationProductID ,
			   qlp.QuoteRequestLocationProductId,
			   qrs2.QuoteRequestStatus ,
			   pr.RowError,
			   pr.PimProductPricingID,
			   cr.CostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.ProductAlias,
			   pr.VendorName,
			   pr.Frequency,
			   pr.Price ,
			   cr.Cost,
			   qr.CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   qlp.ProductType,
			   pr.ProductCode,
			   pr.ProductCodeDesc,
			   pr.secondarySimIndicator,
			   pr.ExternalQuoteLocationProductID,
			   pr.DownloadSpeedInKbps,
			   pr.DisplayDownloadSpeed,
			   pr.UploadSpeedInKbps,
			   pr.DisplayUploadSpeed,
			   pr.IpQuantity,
			   pr.ContractTerm,
			   cr.Term,
			   pr.Market,
			   pr.MCU_Utilities_ID,
			   qlp.IsSurcharge,
			   sm.SurchargeValue,
			   sm.SurchargePercentage
			  ,sr.HouseNumber
			  ,sr.StreetName
			  ,sr.StreetSuffix
			  ,sr.Suite
			  ,sr.SuiteName
			  ,sr.SuiteNumber
			  ,sr.PreDirection
			  ,sr.PostDirection
			  ,sr.AddressExtras
			  ,qr.AddressValidation
			  ,sr.ErrorMessage
			 


		ORDER BY QuoteRequestLocationProductId, VendorName,ProductGroup, ProductRateType
	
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
