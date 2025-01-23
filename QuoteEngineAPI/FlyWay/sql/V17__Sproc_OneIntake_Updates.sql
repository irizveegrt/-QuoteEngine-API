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
   1.1.6      12/11/2024    Bug#130595  LVardhave		  Added condition for handling ATT and FTTB combination in ProductGroupingID of Broadband select.
   1.1.7      01/22/2025    US#132557   JBromley		  Updated Broadband to not return OneIntake quote pim records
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName, 
											CASE 
											    WHEN pr.VendorName = 'ATT' AND ISNULL(pr.ProductAlias, 'N/A') LIKE '%FTTB' THEN 'N/A'  -- For ATT, FTTB don't order by ProductAlias
											ELSE ISNULL(pr.ProductAlias, 'N/A')										    -- For other vendors, order by ProductAlias
											     END) ProductGroupingID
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
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductId and pr.IsActive = 1 AND pr.PartnerResponseLocationProductID IS NULL AND qr.OneIntake = 0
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
PRINT N'Altering [Quote].[GetA3QuoteOutput]'
GO
-- Alter procedure IE: create with parameters, headers and example


ALTER   PROCEDURE [Quote].[GetA3QuoteOutput]( 
	@SessionID              BIGINT = 0,  
	@QuoteRequestID		INT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'QuoteA3',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  3/30/2022     130860      Ilya				Quoting Middleware
   2.0		  12/21/2022    36166       Matina				Added Epots, Grid- BuildingName, graniteQuoteLocationProductID , Guardian
   2.0		  12/23/2022	36166	    Matina				Added QuoteOptionItem
   3.0		  01/04/2022	36166		Matina				Updated Voip to included all voip products
   4.0		  04/10/2023	36166		JamesB				Added QuoteOptionItem for Guardian
   5.0		  05/23/2023	36166		Matina				Added ProductRate for Voicemail Transcription 
   6.0	      5/23/2023					Matina				Added VOC, Guardian optional Service ProductRatType updated.
   7.0		  6/05/2023					Matina				Added VOC separated from Broadband subquery block, Guardian Feature update
   8.0		  6/06/2023					JamesB				Added Edgeboot product as seperate block
   8.1		  6/29/2023					Matina				Updated Proc : Additional new fields. + Mobility ProductRateType corrected 
   9.0		  7/05/2023					JamesB				Updated each product with partner response product details address info and new melissa data address info 
   10.0		  7/14/2023					Matina				EdgeBoot Bunlde : DIA and BB
   11.0		  7/25/2023					Matina				Multiple BB Speed: ReadFlag = f for additional speed from PIMResponse
   12.0		  7/31/2023					JamesB				Adding Company Identification to output
   12.1		  8/8/2023					Matina				Added Operator Contract Ms Team -  OC MS TEAMS in VOIP subquery
   12.2		  9/11/2023					Ilya				Added PortMRC for Edgeboots and its bundle, DIA MappedPrice Applied
   12.3		  11/03/2023				Matina				Added Pimresponse.Market and HPBX Executive Seat ProductRateType
   12.4		  11/13/2023				JamesB				Added Currency Type
   13.0		  11/13/2023				JamesB				Making Download and Upload Speeds in Upper
   14.0		  1/15/2023				    Ilya				Modifiying EPIK - Separate subquery, surchargeMatrix of BB to include BB epik & Utilities ID 
   14.1		  3/25/2024				    JamesB				Change DIA to get Edgeboot and GDN Addon Costs from CMS Table
   14.2		  4/01/2024				    JamesB				Change DIA to to use Masterstream Response when MRC otherwise use PIM Vendor
   14.3		  4/10/2024				    JamesB				Refactor logic in Epik for Surcharge to handle Broadband and Access products
   14.4		  4/29/2024				    JamesB				Change DIA IP Block logic to look for certain quote request statuses
   14.4.1	  4/30/2024				    JamesB				Change DIA IP Block read flag logic
   14.5.2	  5/20/2024				    JamesB				Updated Mobility to display Granite eSIM Optional Servies in the Product Detail 1 field
   14.5.3	  5/29/2024				    JamesB				Updating DIA block to have logic for MNS install when bundled with DIA to use PIM pricing
   14.5.4	  5/29/2024				    JamesB				Adding logic for GDN/MNS when there is an install charge to the product rate type logic
   14.5.5	  6/05/2024				    JamesB				Updating DIA Block for MNS to get cost ID
   14.5.6	  6/12/2024				    JamesB				Adding Product Rate Types for Mobility Granite Multi Carrier Optional Services
   14.5.7	  06/27/2024				JamesB				Updating Epik to support Grid CircuitMRC Product Rate Type
   14.5.8	  07/03/2024				JamesB				Fixing Epik Wireline Surcharge mapping that was producing multiple redudant records in output
   14.5.9	  07/11/2024				JamesB				Updating Epik Wireline surcharge for grid access
   15.0.0	  07/18/2024	US# 110953	JamesB				Updated ProductGrouping Logic for DIA.
   15.0.1	  07/19/2024				JamesB				Add Walmart Tenant Access as vendor for Broadband
   15.0.2	  07/22/2024    US# 109132	JamesB				Adding RCF+ to VoIP for HPBX, DID & Toll Free to SIP
   15.0.3	  07/22/2024    US# 110733	LoukikV				Added new column named - GridLevelTier
   15.0.4	  07/30/2024    US# 113065	LoukikV				Added new column named - BuildingName for DIA, GSE & PIP Product types.
   15.0.5	  08/29/2024	BUG 117816	JamesB				Change RCF+ -> RCF for Business SIP
   15.1.5	  09/09/2024    US# 116929	JamesB				Adding Select Block for BB Quotes fail and return Granite Unmatched instead
   15.1.6	  09/11/2024	US# 119328  LVardhave	  	    Added AddressValidation
   15.1.7	  09/17/2024    BUG#120296	JamesB				Updating Granite Unmatched Readflag logic
   15.1.8	  09/18/2024    BUG#120290	JamesB				Removing CMS Cost from VOIP and Grouping
   15.1.9	  09/19/2024    BUG#120437	JamesB				Refactoring Granite Unmatched into BB Block and refactoring of Readflag logic to support Granite Unmatched scenarios
   15.1.10    10/18/2024                LVardhave           Renamed 'Walmart Tenant Access' to 'Walmart Access'
   15.1.11    10/30/2024    US#125593   LVardhave           Added condition to differentiate edgeboot and edgeboot+ record(BB & DIA) by updating ProductRateType column value.
   15.2.11    11/21/2024    BUG#128173  JamesB				Modifiying the Epik block to add a join and more supporting logic for the read flag.
   15.2.12    11/25/2024    US#121152,  LoukikV      		Added CMS Cost Item for Mobility records.
							   122431  
   15.2.13    12/09/2024    Bug#129970 LoukikV      		Seperated VOIP logic from Mobility. Created seperate select statement for VOIP only.
   15.2.14    12/12/2024    Bug#129284 LoukikV      		Added Starlink code block.
   15.2.15    01/07/2025    Bug#128620 JamesB       		Modified Broadband block to not return PIM Records from BB Update Quote
   15.2.16    01/22/2025    US#132557  JamesB       		Modified Broadband block to return PIM Records from OneIntake Quotes
----

exec [Quote].[GetA3QuoteOutput]  @QuoteRequestID = 2495

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY
	
		CREATE TABLE #AccessResponseProductDetail (QuoteRequestLocationProductId int,
											 PartnerResponseLocationProductID int,
											 ReadFlag varchar(10),
											 RFQNumber varchar(100),
											 CarrierAddress varchar(150) ,
										     CarrierCity varchar(100),
										     CarrierState varchar(100),
										     CarrierZip varchar(100),
										     BuildingStatus varchar(255), 
										     PrequalResults varchar(255),
										     PrequalStatus varchar(255),
										     PartnerStatus varchar(255),
										     PartnerStatusCode varchar(255),
											 Cost decimal(16,4),
											 Total decimal(16,4),
											 ProviderName varchar(150), 
											 CreatedDate DateTime,
											 houseNumber varchar(15),
											 houseNumberSuffix varchar(15),
											 streetPrefix varchar(15),
											 streetName varchar(15),
											 streetSuffix varchar(15),
											 Thoroughfare varchar(15),
											 unitType varchar(25),
											 unitValue varchar(25),
											 elevationType varchar(50),
											 elevationValue varchar(50),
											 structureType varchar(50),
											 structureValue varchar(50),
											 rangeStartNumber varchar(50),
											 rangeEndNumber varchar(50),
											 rangeSideType varchar(50),
											 BuildingName varchar(255)
											 )


		INSERT INTO #AccessResponseProductDetail (QuoteRequestLocationProductId, 
											PartnerResponseLocationProductID, 
											ReadFlag,RFQNumber, 
											CarrierAddress, 
											CarrierCity,
											CarrierState,
											CarrierZip,
											BuildingStatus,
											PrequalResults,
											PrequalStatus,
											PartnerStatus,
											PartnerStatusCode,
											Cost,
											Total,
											ProviderName,
											CreatedDate,
											houseNumber,
											houseNumberSuffix,
											streetPrefix,
											streetName,
											streetSuffix,
											Thoroughfare,
											unitType,
											unitValue,
											elevationType,
											elevationValue,
											structureType,
											structureValue,
											rangeStartNumber,
											rangeEndNumber,
											rangeSideType,
											BuildingName
											)

					SELECT qlp.QuoteRequestLocationProductId, 
							plp.PartnerResponseLocationProductID, 
							ReadFlag,
							RFQNumber, 
							plp.Address, 
							plp.City,
							plp.State,
							plp.Zip,
							plp.GraniteNetworkStatus, --LocationServiceStatus,
							PrequalResults,
							PrequalStatus,
							NULL PartnerStatus,
							NULL PartnerStatusCode,
							cost,
							Total,
							plp.ProviderName,
							plp.CreatedDate,
							plp.houseNumber,
							plp.houseNumberSuffix,
							plp.streetPrefix,
							plp.streetName,
							plp.streetSuffix,
							plp.Thoroughfare,
							plp.unitType,
							plp.unitValue,
							plp.elevationType,
							plp.elevationValue,
							plp.structureType,
							plp.structureValue,
							plp.rangeStartNumber,
							plp.rangeEndNumber,
							plp.rangeSideType,
							plp.BuildingName
					FROM Quote.QuoteRequest qr
					JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
					JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
					JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID
					--LEFT JOIN Serviceability.PartnerResponseLocationProductLink lpl ON plp.PartnerResponseLocationProductID = lpl.PartnerResponseLocationProductID
					--LEFT JOIN Serviceability.PartnerResponse prp ON lpl.PartnerResponseId = prp.PartnerResponseId
					WHERE qr.QuoteRequestID = @QuoteRequestID
					AND qlp.ProductType IN ('GSE','PIP','DIA')
					--and ReadFlag = 't'

			CREATE TABLE #EmptyRecords (QuoteRequestLocationProductId INT,
										ProductRateType VARCHAR(50),
										ReadFlag VARCHAR(1))

			INSERT INTO #EmptyRecords (QuoteRequestLocationProductId, ProductRateType,ReadFlag)
			SELECT p.QuoteRequestLocationProductId, 'MONTHLY SERVICE', 't'
			FROM Quote.QuoteRequestLocationProduct p
			JOIN Quote.QuoteRequestLocation l ON p.QuoteRequestLocationID = l.QuoteRequestLocationID
			JOIN Quote.QuoteRequestStatus s ON p.QuoteLocationProductStatusId = s.QuoteRequestStatusID
			WHERE l.QuoteRequestID = @QuoteRequestID
			AND p.ProductType = 'DIA'
			AND s.QuoteRequestStatus <> 'CompletedPIM'

			INSERT INTO #EmptyRecords (QuoteRequestLocationProductId, ProductRateType,ReadFlag)
			SELECT p.QuoteRequestLocationProductId, 'IP BLOCK', 't'
			FROM Quote.QuoteRequestLocationProduct p
			JOIN Quote.QuoteRequestLocation l ON p.QuoteRequestLocationID = l.QuoteRequestLocationID
			JOIN Quote.QuoteRequestStatus s ON p.QuoteLocationProductStatusId = s.QuoteRequestStatusID
			WHERE l.QuoteRequestID = @QuoteRequestID
			AND p.ProductType = 'DIA'
			AND s.QuoteRequestStatus IN ('CompletedPIM', 'CompletedCMS', 'NoQuoteFound', 'NoCMSCostFound', 'ErrorCMS', 'ManualReviewNeeded', 'SentToA3')
			AND p.IpQuantity > 4

			INSERT INTO #EmptyRecords (QuoteRequestLocationProductId, ProductRateType,ReadFlag)
			SELECT p.QuoteRequestLocationProductId, 'DEVICE', 't'
			FROM Quote.QuoteRequestLocationProduct p
			JOIN Quote.QuoteRequestLocation l ON p.QuoteRequestLocationID = l.QuoteRequestLocationID
			JOIN Quote.QuoteRequestStatus s ON p.QuoteLocationProductStatusId = s.QuoteRequestStatusID
			WHERE l.QuoteRequestID = @QuoteRequestID
			AND p.ProductType = 'DIA'
			AND s.QuoteRequestStatus <> 'CompletedPIM'
			AND p.RouterRequested = 1

			INSERT INTO #EmptyRecords (QuoteRequestLocationProductId, ProductRateType,ReadFlag)
			SELECT p.QuoteRequestLocationProductId, 'Service Activation', 't'
			FROM Quote.QuoteRequestLocationProduct p
			JOIN Quote.QuoteRequestLocation l ON p.QuoteRequestLocationID = l.QuoteRequestLocationID
			JOIN Quote.QuoteRequestStatus s ON p.QuoteLocationProductStatusId = s.QuoteRequestStatusID
			WHERE l.QuoteRequestID = @QuoteRequestID
			AND p.ProductType = 'DIA'
			AND s.QuoteRequestStatus <> 'CompletedPIM'		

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
			   CASE WHEN pr.ProductDetail2 = 'IP BLOCK' THEN ISNULL(ISNULL(er.ReadFlag,plp.ReadFlag),'t') ELSE ISNULL(ISNULL(plp.ReadFlag,er.ReadFlag),'t') END ReadFlag,
			   plp.RFQNumber , 
			   pr.PimProductPricingID,
			   CASE WHEN pr.ProductCodeDesc IN ('Advanced Monitoring - Access', 'edgeboot') OR pr.ProductCodeDesc LIKE 'Managed Network Services%' THEN cr.CostItemID
					ELSE NULL
			   END CMSCostItemID, 
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   CASE WHEN pr.ProductDetail1 = 'MONTHLY SERVICE' THEN plp.ProviderName
					ELSE pr.VendorName
					END [VendorName],
			   pr.Frequency,
			   CASE WHEN pr.ProductDetail1 IN ('MONTHLY SERVICE','SERVICE ACTIVATION') AND pr.ExternalQuoteLocationProductID IS NULL THEN plp.Cost
					WHEN pr.ProductCodeDesc LIKE 'Managed Network Services%' OR pr.ProductCodeDesc = 'edgeboot' THEN cr.Cost
				    ELSE pr.MappedCost
			   END Cost,
			   CASE WHEN pr.ProductDetail1 IN ('MONTHLY SERVICE','SERVICE ACTIVATION') AND pr.ExternalQuoteLocationProductID IS NULL THEN plp.Total
					WHEN pr.ProductDetail2 = 'IP BLOCK' THEN (case when pr.Price = 0 then pr.MappedPrice else pr.Price END)
				    ELSE pr.Price
			   END Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   case when pr.ProductCode = 'edgeboot-Port' then 'PORTMRC' 
			        WHEN pr.ProductCodeDesc = 'edgeboot+' THEN 'DEVICE+'
			   ELSE    ISNULL(ISNULL(ISNULL(pr.ProductDetail2, pr.ProductDetail1),er.ProductRateType),'Monthly Service') END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   plp.CarrierAddress,
			   plp.CarrierCity,
			   plp.CarrierState,
			   plp.CarrierZip,
			   CASE WHEN plp.BuildingStatus = 'OnNet' THEN 'Yes'
			        WHEN plp.BuildingStatus = 'OffNet' THEN 'No'
				ELSE plp.BuildingStatus
			   END BuildingStatus , 
			   plp.PrequalResults,
			   plp.PrequalStatus,
			   plp.PartnerStatus,
			   plp.PartnerStatusCode,
			   NULL ServiceabilityID, 
			  plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY CASE 
										  WHEN pr.ProductDetail2 = 'IP BLOCK' THEN 
											   pr.VendorName
											   ELSE plp.ProviderName 
										  END) ProductGrouping
			  ,RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID   ORDER BY plp.createddate DESC, plp.RFQNumber DESC) Rank1
			  ,CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargePercentage ELSE NULL END SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,NULL CarrierMaxDownloadSpeed
			  ,NULL CarrierMaxUploadSpeed
			  ,plp.BuildingName [BuildingName]
			  ,NULL[CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN #AccessResponseProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteRequestLocationProductId
		LEFT JOIN InternalService.PIMResponse pr ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID
		LEFT JOIN InternalService.CMSResponse cr ON pr.PIMResponseId = cr.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qrl.state = sm.StateCode AND sm.Product = 'Access'
		LEFT JOIN #EmptyRecords er ON qlp.QuoteRequestLocationProductId = er.QuoteRequestLocationProductId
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
			   CASE WHEN qrs2.QuoteRequestStatus = 'NoCarrierFound' AND ISNULL(plp.ReadFlag,'t') = 'f' THEN 't' 
					WHEN pr.BBIsAdditionalSpeed = 1 AND pr.ProductType='Service' and pr.ProductDetail2='MONTHLY SERVICE' THEN 'f' -- For BB Multiple speed that is not marked as Additionalflag = 1 
					ELSE 
						CASE 
							WHEN (pr.ProductDesc = 'WIRELESS BROADBAND' AND pr.VendorName = 'Granite') OR (pr.ProductDesc = 'Wireless Router' AND pr.VendorName = 'CRADLEPOINT') THEN 't' 
							WHEN pr.ProductDesc = 'Wireless Router' AND pr.VendorName = 'IN HAND' THEN 'f'
							WHEN pr.VendorName = 'GRANITE RURAL BROADBAND' AND plp.PrequalStatus = 'Pass' AND NOT EXISTS (SELECT 1
																									 FROM Serviceability.PartnerResponseLocationProductDetail pr2
																									 WHERE pr2.QuoteLocationProductID = qlp.QuoteRequestLocationProductId
																										AND pr2.PrequalStatus = 'Pass'
																										AND pr2.GraniteVendor <> 'Granite Rural Broadband') THEN 'f'
							ELSE ISNULL(plp.ReadFlag,'t') 
						END
				END ReadFlag,
			   plp.RFQNumber , 
			   pr.PimProductPricingID,
			   cm.CostItemID CMSCostItemID, 
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   CASE WHEN pr.VendorName = 'ATT' AND pr.ProductAlias = 'FTTB' THEN pr.ProductGroup + '-' + pr.ProductAlias ELSE pr.ProductGroup END ProductGroup,
			   CASE WHEN plp.ProviderName = 'Walmart Access' AND pr.ProductDetail1 = 'MONTHLY SERVICE' AND pr.ProductDesc = 'DIA' THEN plp.ProviderName ELSE pr.VendorName END VendorName,
			   pr.Frequency,
			   ISNULL(cm.Cost,0) Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN pr.ProductDesc = 'EMULATED POTS' AND pr.ProductDetail2 = 'Monthly Service' THEN 'VOICE'
			        when pr.ProductCode = 'edgeboot-Port' then 'PORTMRC' 
					WHEN pr.ProductCodeDesc = 'edgeboot+' THEN 'DEVICE+'
			   ELSE ISNULL(ISNULL(pr.ProductDetail2, pr.ProductDetail1),'Monthly Service') 
			   END ProductRateType,
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,	
			   (CASE WHEN pr.Market ='N/A' THEN NULL ELSE pr.Market End) Market, 
			   pr.MCU_Utilities_ID,
			   plp.[Address] CarrierAddress,
			   plp.City CarrierCity,
			   plp.State CarrierState,
			   plp.Zip CarrierZip,
			   plp.LocationServiceStatus BuildingStatus, 
			   plp.PrequalResults,
			   plp.PrequalStatus,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,plp.DownloadSpeed
			  ,plp.UploadSpeed
			  ,plp.BuildingName
			  ,cm.Term [CMSVendorTerm]
			  ,plp.GridLevelTier [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN InternalService.PIMResponse pr ON pr.QuoteLocationProductId = qlp.QuoteRequestLocationProductId
			AND pr.IsActive = 1
			AND (pr.PartnerResponseLocationProductID IS NOT NULL OR qr.OneIntake = 1)
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.SurchargeMatrix sm ON qrl.state = sm.StateCode 
			AND sm.Product = (CASE WHEN
								pr.ProductFamily ='Access' THEN 'Access' 
								ELSE 'Broadband' END)
			AND pr.VendorName =(CASE WHEN pr.ProductFamily ='Access'  THEN pr.VendorName ELSE sm.VendorName END)
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('Broadband','Grid')
	    AND (pr.VendorName IS NOT NULL OR qrs2.QuoteRequestStatus <> 'CompletedPIM')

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
			   CASE WHEN qrs2.QuoteRequestStatus = 'NoCarrierFound' AND ISNULL(plp.ReadFlag,'t') = 'f' THEN 't' ELSE ISNULL(plp.ReadFlag,'t') END ReadFlag,
			   plp.RFQNumber , 
			   pr.PimProductPricingID,
			   NULL CMSCostItemID, 
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup  ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   (SELECT SUM(ISNULL(cm1.Cost,0)) Cost FROM InternalService.CMSResponse cm1 
				WHERE cm1.PIMResponseId = pr.PIMResponseId GROUP BY cm1.PIMResponseId) Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN pr.ProductDesc = 'VOICEMAIL' AND pr.ProductDetail2 = 'Monthly Service' THEN 'VOICEMAIL'
			   ELSE ISNULL(ISNULL(pr.ProductDetail2, pr.ProductDetail1),'Monthly Service') 
			   END ProductRateType,
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,
			   NULL Market,	 
			   pr.MCU_Utilities_ID,
			   plp.[Address] CarrierAddress,
			   plp.City CarrierCity,
			   plp.State CarrierState,
			   plp.Zip CarrierZip,
			   plp.LocationServiceStatus BuildingStatus, 
			   plp.PrequalResults,
			   plp.PrequalStatus,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,NULL SurchargePercentage
			  ,NULL SurchargeValue
			  ,plp.DownloadSpeed
			  ,plp.UploadSpeed
			  ,plp.BuildingName
			  ,cm.Term [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('VOC')
	    AND (pr.VendorName IS NOT NULL OR qrs2.QuoteRequestStatus <> 'CompletedPIM')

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
			   qlp.ExternalQuoteLocationProductID  graniteQuoteLocationProductID,
			   qlp.QuoteRequestLocationProductId,
			   qrs2.QuoteRequestStatus QuoteRecordStatus,
			     CASE WHEN (pr.RowError IS NULL OR pr.RowError ='') AND qrs2.QuoteRequestStatus <> 'CompletedPIM' THEN qrs2.QuoteRequestStatus ELSE pr.RowError END  RecordErrorInfo,
			   ISNULL(plp.ReadFlag, 't') [ReadFlag],
			   NULL , 
			   pr.PimProductPricingID,
			   cm.CostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   ISNULL(cm.Cost,0) Cost,
			   CASE WHEN qlp.ProductType = 'EPIK' AND pr.ProductType = 'Software' AND qlp.Term = 5 THEN 39.95
					WHEN qlp.ProductType = 'EPIK' AND pr.ProductType = 'Software' AND qlp.Term = 4 THEN 49.95
					WHEN qlp.ProductType = 'EPIK' AND pr.ProductType = 'Software'  AND qlp.Term = 2 THEN 99.95
					WHEN qlp.ProductType = 'EPIK' AND pr.ProductType = 'Software'  AND qlp.Term = 1 THEN 139.95
			   ELSE pr.Price 
			   END Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN qlp.ProductType ='Equipment' THEN 'Equipment' 
					 WHEN qlp.ProductType ='Epik'  AND pr.ProductType = 'Software'  THEN 'Monthly Service'
					 WHEN 
						(qlp.ProductType ='Epik'  AND pr.ProductFamily = 'Broadband' and pr.ProductDetail2 = 'MONTHLY SERVICE') OR
						(qlp.ProductType ='Epik'  AND pr.ProductDesc = 'DIA' and pr.ProductDetail1 = 'MONTHLY SERVICE')
						THEN 'CircuitMRC'
					 WHEN qlp.ProductType ='Epik'  AND pr.ProductType <> 'Software' and  pr.ProductFamily <> 'Broadband' THEN 'Epik'
					ELSE qlp.ProductType
			   END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			    UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   NULL CarrierAddress,
			   NULL CarrierCity,
			   NULL CarrierState,
			   NULL CarrierZip,
			   NULL BuildingStatus, 
			   NULL,
			   NULL,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   NULL [houseNumber]
			  ,NULL [houseNumberSuffix]
			  ,NULL [streetPrefix]
			  ,NULL [streetName]
			  ,NULL[streetSuffix]
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
			  ,NULL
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGroupingID
			  ,NULL
			  ,CASE WHEN pr.ProductFamily = 'Broadband' THEN 
			   CASE WHEN qlp.IsSurcharge = 1  AND qr.QuoteBusinessUnit <> 'Wholesale' AND pr.VendorName = sm.VendorName 
			   THEN sm.SurchargePercentage ELSE NULL END 
			   ELSE CASE WHEN qlp.IsSurcharge = 1  AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargePercentage ELSE NULL END 
			   END [SurchargePercentage]
			  ,CASE WHEN pr.ProductFamily = 'Broadband' THEN
			   CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' AND pr.VendorName = sm.VendorName 
			   THEN sm.SurchargeValue ELSE NULL END 
			   ELSE CASE WHEN qlp.IsSurcharge = 1 AND qr.QuoteBusinessUnit <> 'Wholesale' THEN sm.SurchargeValue ELSE NULL END
			   END [SurchargeValue]
			  ,NULL
			  ,NULL
			  ,NULL [BuildingName]
			  ,cm.Term [CMSVendorTerm] 
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			 
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON plp.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.SurchargeMatrix sm ON qrl.state = sm.StateCode AND sm.Product = pr.ProductFamily AND pr.VendorName =(CASE WHEN pr.ProductFamily ='Access' THEN pr.VendorName ELSE sm.VendorName END)
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('EPIK')

		UNION ALL
		--Eqipment,Guardian and Pots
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
			   qlp.ExternalQuoteLocationProductID  graniteQuoteLocationProductID,
			   qlp.QuoteRequestLocationProductId,
			   qrs2.QuoteRequestStatus QuoteRecordStatus,
			     CASE WHEN (pr.RowError IS NULL OR pr.RowError ='') AND qrs2.QuoteRequestStatus <> 'CompletedPIM' THEN qrs2.QuoteRequestStatus ELSE pr.RowError END  RecordErrorInfo,
			   't',
			   NULL , 
			   pr.PimProductPricingID,
			   cm.CostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   ISNULL(cm.Cost,0) Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN qlp.ProductType ='Equipment' THEN 'Equipment' 
					 
				WHEN qlp.ProductType ='Guardian' AND pr.ExternalQuoteLocationProductID IS NULL AND pr.Frequency = 'Monthly' THEN 'PROFESSIONAL SERVICE'	
				WHEN qlp.ProductType ='Guardian' AND pr.ExternalQuoteLocationProductID IS NULL AND pr.Frequency = 'One-Time' THEN pr.ProductDetail1	
			    WHEN qlp.ProductType ='Guardian' AND pr.ExternalQuoteLocationProductID IS NOT NULL	THEN pr.ProductCodeDesc	

					--POTS
					 WHEN qlp.ProductType ='POTs' AND pr.ProductDesc = 'Main Line' THEN 'Main Line'
					  WHEN qlp.ProductType ='POTs' AND pr.ProductCode = 'PICC' THEN 'PICC'
					  WHEN qlp.ProductType ='POTs' AND pr.ProductDetail1 = 'Property Tax Assessment' AND pr.ProductDesc <> 'Main Line' THEN 'PTA'
					  WHEN qlp.ProductType ='POTs' AND pr.ProductDetail1 = 'Property Tax Recovery' AND pr.ProductDesc <> 'Main Line'  THEN 'PTR'
					  WHEN qlp.ProductType ='POTs' AND pr.ProductDetail1 NOT IN (' Property Tax Recovery','Property Tax Assessment') AND pr.ProductCode <> 'PICC' THEN pr.ProductDetail1
					ELSE qlp.ProductType
			   END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DownloadSpeedInKbps AS VARCHAR)),
			   UPPER(CAST(pr.UploadSpeedInKbps AS VARCHAR)),
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   NULL CarrierAddress,
			   NULL CarrierCity,
			   NULL CarrierState,
			   NULL CarrierZip,
			   NULL BuildingStatus, 
			   NULL,
			   NULL,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGroupingID
			  ,NULL
			  ,CASE WHEN qlp.IsSurcharge = 1  THEN sm.SurchargePercentage ELSE NULL END SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1  THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,NULL
			  ,NULL
			  ,NULL [BuildingName]
			  ,cm.Term [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qlp.ProductType = sm.Product
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('Equipment','Guardian','POTs')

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
			   CASE WHEN qrs2.QuoteRequestStatus = 'NoCarrierFound' AND ISNULL(plp.ReadFlag,'t') = 'f' THEN 't' ELSE ISNULL(plp.ReadFlag,'t') END ReadFlag,
			   plp.RFQNumber , 
			   pr.PimProductPricingID,
			   NULL CMSCostItemID, 
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup  ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   (SELECT SUM(ISNULL(cm1.Cost,0)) Cost FROM InternalService.CMSResponse cm1 
				WHERE cm1.PIMResponseId = pr.PIMResponseId GROUP BY cm1.PIMResponseId) Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE WHEN pr.ProductDetail1 = 'Device' OR pr.ProductDetail1 = 'Service Activation' THEN dbo.fnInitCap(pr.ProductDetail1) 
					when pr.ProductCode = 'edgeboot-Port' then 'PORTMRC' 
				ELSE ISNULL(pr.ProductDetail2, 'Monthly Service') END ProductRateType,
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DisplayDownloadSpeed AS VARCHAR)) DownloadSpeedInKbps,
			   UPPER(CAST(pr.DisplayUploadSpeed AS VARCHAR)) UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   plp.[Address] CarrierAddress,
			   plp.City CarrierCity,
			   plp.State CarrierState,
			   plp.Zip CarrierZip,
			   plp.LocationServiceStatus BuildingStatus, 
			   plp.PrequalResults,
			   plp.PrequalStatus,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,NULL SurchargePercentage
			  ,NULL SurchargeValue
			  ,plp.DownloadSpeed
			  ,plp.UploadSpeed
			  ,plp.BuildingName
			  ,cr.Term [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cr ON pr.PIMResponseId = cr.PIMResponseId
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductType IN ('Edgeboot')	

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
			   't',
			   NULL , 
			   pr.PimProductPricingID,
			   CASE WHEN cm.CostItemID IS NOT NULL THEN cm.CostItemID
				    ELSE NULL END CMSCostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   ISNULL(cm.Cost,0)  Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   CASE WHEN pr.ProductDesc <> 'Data' AND pr.ProductType = 'Enhanced Feature' AND  pr.ProductCodeDesc IS NOT NULL AND pr.VendorName = 'GRANITE ESIM' THEN pr.ProductCodeDesc
			   ELSE pr.ProductDetail1
			   END [ProductDetail1],
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE 
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductType = 'Service' AND secondarySimIndicator = 0 THEN 'MobilityPlan'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductType = 'Service'AND secondarySimIndicator = 1 THEN 'MobilityPlan2'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductType = 'Equipment' AND pr.ProductDesc <> 'SIM CARD'   THEN 'MobilityDevice'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductDetail1 = 'MOBILE SECURITY/COMPLIANCE'    THEN 'MobilitySecurity'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductDetail1 = 'Data Overage'    THEN 'Noverage'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductDetail1 = 'Static IP'    THEN 'StaticIP'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductCodeDesc LIKE '%eSIM Throttle%'    THEN 'ThrottleControl'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductCodeDesc LIKE '%eSIM Traffic Block%'    THEN 'TrafficControl'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductCodeDesc = 'No Entertainment'    THEN 'NoEntertainment'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductCodeDesc = 'Business Only'    THEN 'BusinessOnly'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductCodeDesc = 'No Adult Content'    THEN 'NoAdultContent'
					WHEN qlp.ProductType = 'Mobility' AND pr.ProductDesc = 'SIM CARD'  THEN 'SIMCard'					
					ELSE CASE WHEN qlp.ProductType = 'Mobility' THEN 'MobilityPlan' 
			    END

			   END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DownloadSpeedInKbps AS VARCHAR)),
			   UPPER(CAST(pr.UploadSpeedInKbps AS VARCHAR)),
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   NULL CarrierAddress,
			   NULL CarrierCity,
			   NULL CarrierState,
			   NULL CarrierZip,
			   NULL BuildingStatus, 
			   NULL,
			   NULL,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGroupingID
			  ,NULL
			  ,NULL SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1  THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,NULL
			  ,NULL
			  ,NULL [BuildingName]
			  ,NULL [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qlp.ProductType = sm.Product
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductFamily IN ('Mobility') 
		AND qlp.ProductType <> 'Equipment'		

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
			   't',
			   NULL , 
			   pr.PimProductPricingID,
			   NULL CMSCostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   ISNULL(cm.Cost,0)  Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
		       CASE  WHEN pr.ProductDetail1 ='MANAGED SERVICES' THEN 'Monthly Service'             -- Main Plan Service 
			         WHEN pr.ProductDetail1 ='USAGE' THEN 'AdditionalDataPlan'	                   -- Additional Data Plan
				     WHEN pr.ProductDetail1 ='DEVICE' AND pr.ProductDesc ='ROUTER' 
					  AND pr.ProductCodeDesc LIKE '%edgebootPro Bundle%' THEN 'AddOnService'       -- Edgeboot Device & Service
					 WHEN pr.ProductDetail1 ='INSTALLATION' THEN 'Activation'                      -- Activation	 
					 ELSE qlp.ProductType
			   END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DownloadSpeedInKbps AS VARCHAR)),
			   UPPER(CAST(pr.UploadSpeedInKbps AS VARCHAR)),
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   NULL CarrierAddress,
			   NULL CarrierCity,
			   NULL CarrierState,
			   NULL CarrierZip,
			   NULL BuildingStatus, 
			   NULL,
			   NULL,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGroupingID
			  ,NULL
			  ,NULL SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1  THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,NULL
			  ,NULL
			  ,NULL [BuildingName]
			  ,NULL [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qlp.ProductType = sm.Product
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductFamily IN ('Managed Starlink') 
		AND qlp.ProductType <> 'Equipment'		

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
			   't',
			   NULL , 
			   pr.PimProductPricingID,
			   NULL CMSCostItemID,
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   SUM(ISNULL(cm.Cost,0))  Cost,
			   pr.Price Rate,
			   CASE WHEN qr.CurrencyType IS NULL THEN 'USD'
				    ELSE qr.CurrencyType
			   END CurrencyType,
			   CASE WHEN pr.ProductDesc <> 'Data' AND pr.ProductType = 'Enhanced Feature' AND  pr.ProductCodeDesc IS NOT NULL AND pr.VendorName = 'GRANITE ESIM' THEN pr.ProductCodeDesc
			   ELSE pr.ProductDetail1
			   END [ProductDetail1],
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   CASE 
					--ePOTs
					WHEN qlp.ProductType ='ePOTs' AND pr.ProductType='Service' AND pr.ProductDesc='EMULATED POTS'  THEN 'MONTHLY SERVICE' 
					WHEN qlp.ProductType ='ePOTs' AND (pr.ProductType='Feature' OR pr.ProductType='Enhanced Feature')  THEN pr.ProductCodeDesc
					WHEN qlp.ProductType ='ePOTs' AND pr.ProductType = 'Equipment'   THEN 'Device'

					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Merged Voice - Executive Seat' THEN 'ExecutiveSeat'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Executive Meeting w/25 Participants' THEN 'MeetingUpgrade'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Executive Meeting w/100 Participants' THEN 'MeetingUpgrade'
					
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc LIKE '%Base Seat%' THEN 'BaseSeat'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc LIKE '%Business Seat%' THEN 'BusinessSeat'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc LIKE '%Soft Seat%' THEN 'SoftSeat'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'TOLL-FREE NUMBER' THEN 'TollFree'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductCodeDesc = 'Direct Inward Dialing' THEN 'DID'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Call Path' THEN 'CallPath'	 
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Granite Connector' THEN	'GraniteConnector'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Call Recording' THEN	'CallRecording'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Voice Mail Transcription Service' THEN	'Voicemail Transcription'
					WHEN qlp.ProductType = 'HPBX' AND pr.ProductType = 'Equipment'   THEN 'Device'

					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductCodeDesc = 'Voice Operator Panel' THEN	'VoiceOperatorPanel'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'AUTO ATTENDANT' AND pr.ProductType='Enhanced Feature'  AND  pr.ProductCodeDesc ='Easy Auto Attendant' THEN 'EasyAA'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'AUTO ATTENDANT' AND pr.ProductType='Enhanced Feature'  AND  pr.ProductCodeDesc ='Premium Auto Attendant' THEN 'PremiumAA'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'HOSTED PBX' AND pr.ProductDetail1 = 'MLHG' THEN	'MULTILINEHUNT'
					WHEN qlp.ProductType ='HPBX' AND pr.ProductDesc = 'VOICEMAIL' AND pr.ProductType='Enhanced Feature'  THEN pr.ProductDesc
					
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc = 'BUSINESS SIP TRUNK' AND pr.ProductDetail1 = 'Call Path' THEN 'CallPath'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc = 'RCF' THEN 'RCF'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc = 'BUSINESS SIP TRUNK' AND pr.ProductDetail1 = 'DID NEW' THEN 'DID'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc  = 'E911' THEN 'E911'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.AccessType = 'BUSINESS SIP TRUNK' AND pr.ProductDetail1 = 'PORTAL' THEN 'PORTAL'	 
					WHEN qlp.ProductType ='Business SIP'  AND pr.ProductDesc = 'ROUTING' AND pr.ProductDetail1 = 'OVERFLOW' THEN 'FAILOVER'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc = 'TOLL-FREE NUMBER'  THEN 'TollFree'	 
					WHEN qlp.ProductType ='Business SIP'  AND pr.ProductCodeDesc LIKE '%LD Usage%' THEN 'LDUsage'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductDesc = 'BUSINESS SIP TRUNK'  AND pr.ProductDetail2 = 'BURSTING' THEN 'BURSTING'	 
					WHEN qlp.ProductType ='Business SIP' AND pr.ProductCodeDesc = 'Cloud Contact Center' THEN 'CloudContact'
					WHEN pr.ProductDesc = 'ACD' AND pr.ProductDetail1 = 'STEERING NUMBER' THEN 'ACDSteering'
					WHEN pr.ProductDesc = 'ACD' AND pr.ProductDetail1 = 'LICENSE' THEN 'CloudContact'
					
					WHEN pr.productDesc = 'OC MS TEAMS' AND pr.ProductDetail1 = 'STEERING NUMBER'    THEN 'MONTHLY SERVICE'
					WHEN pr.AccessType = 'OC MS TEAMS' AND pr.ProductDetail1 = 'EUCL'    THEN 'NAC'
					WHEN pr.productDesc = 'OC MS TEAMS' AND pr.ProductDetail1 = 'USAGE'    THEN 'Usage'

					ELSE CASE WHEN qlp.ProductType = 'HPBX' THEN 'BaseSeat' 
							  WHEN qlp.ProductType = 'Business SIP' THEN 'CallPath' END

			   END ProductRateType, 
			   CASE WHEN pr.ExternalQuoteLocationProductID IS NOT NULL THEN pr.ExternalQuoteLocationProductID ELSE NULL END QuoteOptionItem,
			   UPPER(CAST(pr.DownloadSpeedInKbps AS VARCHAR)),
			   UPPER(CAST(pr.UploadSpeedInKbps AS VARCHAR)),
			   pr.IpQuantity,
			   pr.ContractTerm,	 
			   NULL Market,
			   pr.MCU_Utilities_ID,
			   NULL CarrierAddress,
			   NULL CarrierCity,
			   NULL CarrierState,
			   NULL CarrierZip,
			   NULL BuildingStatus, 
			   NULL,
			   NULL,
			   NULL,
			   NULL,
			   NULL ServiceabilityID, 
			   plp.houseNumber [houseNumber]
			  ,plp.houseNumberSuffix [houseNumberSuffix]
			  ,plp.streetPrefix [streetPrefix]
			  ,plp.[StreetName] [streetName]
			  ,plp.[StreetSuffix] [streetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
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
			  ,DENSE_RANK()OVER(PARTITION BY qlp.QuoteRequestLocationProductID ORDER BY pr.VendorName ) ProductGroupingID
			  ,NULL
			  ,NULL SurchargePercentage
			  ,CASE WHEN qlp.IsSurcharge = 1  THEN sm.SurchargeValue ELSE NULL END SurchargeValue
			  ,NULL
			  ,NULL
			  ,NULL [BuildingName]
			  ,NULL [CMSVendorTerm]
			  ,NULL [GridLevelTier]
			  ,qr.AddressValidation			  
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON qlp.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON qrl.QuoteRequestLocationID = sr.QuoteRequestLocationID
		LEFT JOIN Serviceability.PartnerResponseLocationProductDetail plp ON qlp.QuoteRequestLocationProductId = plp.QuoteLocationProductID AND plp.InactiveDate IS NULL
		LEFT JOIN InternalService.PIMResponse pr ON qlp.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.CMSResponse cm ON pr.PIMResponseId = cm.PIMResponseId
		LEFT JOIN InternalService.SurchargeMatrix sm ON qlp.ProductType = sm.Product
		WHERE qr.QuoteRequestID = @QuoteRequestID
		AND qlp.ProductFamily IN ('VOIP') 
		AND qlp.ProductType <> 'Equipment'
			GROUP BY qr.QuoteRequestID,
			   qr.Environment,
			   qrs.QuoteRequestStatus,
			   qr.CompanyID,
			   qr.ExternalQuoteID ,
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
			   pr.ProductFamily,
			   pr.ProductType,
			   pr.AccessType,
			   pr.ProductDesc,
			   pr.ProductGroup,
			   pr.VendorName,
			   pr.Frequency,
			   pr.Price,
			   qr.CurrencyType,
			   pr.ProductDetail1,
			   pr.ProductDetail2,
			   pr.ProductDetail3,
			   qlp.ProductType,
			   pr.ProductCodeDesc,
			   pr.secondarySimIndicator,
			   pr.ExternalQuoteLocationProductID,
			   pr.DownloadSpeedInKbps,
			   pr.UploadSpeedInKbps,
			   pr.IpQuantity,
			   pr.ContractTerm,
			   pr.Market,
			   pr.MCU_Utilities_ID,
			   qlp.IsSurcharge,
			   sm.SurchargeValue,
			   plp.houseNumber
			  ,plp.houseNumberSuffix
			  ,plp.streetPrefix
			  ,plp.[StreetName]
			  ,plp.[StreetSuffix]
			  ,plp.[Thoroughfare]
			  ,plp.[unitType]
			  ,plp.[unitValue]
			  ,plp.[elevationType]
			  ,plp.[elevationValue]
			  ,plp.[structureType]
			  ,plp.[structureValue]
			  ,plp.[rangeStartNumber]
			  ,plp.[rangeEndNumber]
			  ,plp.[rangeSideType]
			  ,sr.HouseNumber
			  ,sr.StreetName
			  ,sr.StreetSuffix
			  ,sr.Suite
			  ,sr.SuiteName
			  ,sr.SuiteNumber
			  ,sr.PreDirection
			  ,sr.PostDirection
			  ,sr.AddressExtras
			  ,sr.ErrorMessage
			  ,qr.AddressValidation			 

		ORDER BY QuoteRequestLocationProductId, VendorName,ProductGroup, ProductRateType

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
PRINT N'Altering [Quote].[GetLocationProductsByLocation]'
GO


ALTER       PROCEDURE [Quote].[GetLocationProductsByLocation]( 
	@SessionID              BIGINT = 0,  
	@QuoteRequestLocationID		INT, 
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
   2.0		  12/19/2022     36166      Matina		      Added additional fields
   3.0		  06/01/2023				JBromley		  Added Product Service Level Tier
   4.0		  08/02/2023				JBromley		  Added Company ID
   5.0		  08/14/2023				JBromley		  Added New Address 2 Logic
   6.0		  10/06/2023				JBromley		  Adding Country Code
   7.0		  11/08/2023				Matina			  Adding Quote Curreny Type
   8.0		  12/15/2023				Matina			  Adding Location GridConsumer
   8.1		  01/17/2025				JBromley		  Adding OneIntake column
----



*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		SELECT  qr.QuoteRequestID,
			   qr.ExternalQuoteID,
			   qr.ParentMacnum,
			   qr.QuoteRequestStatusID,
			   qrs.QuoteRequestStatus,
			   qr.CompanyID,
			   qr.OneIntake,
			   qr.QuoteCustomerName,
			   qr.QuoteContactName,
			   qr.QuoteContactNumber,
			   qr.QuoteContactEmail,
			   qr.QuoteBusinessUnit,
			   qr.CurrencyType,
			   l.QuoteRequestLocationID,
			   l.LocationName,
			   l.LocationAddress,
			   l.City,
			   l.State,
			   l.ZipCode,
			   l.BuildingApt,
			   l.FloorSuite,
			   isnull(l.PhoneNumber,'555555')PhoneNumber,
			   l.GridConfirmed,
			   sr.Address1 StandardizedAddress1,
			   CASE 
				  WHEN sr.Address2 IS NULL OR sr.Address2 = '' THEN CONCAT(sr.Suite, ' ', sr.AddressExtras)
				  ELSE sr.Address2
			   END AS StandardizedAddress2,
			   sr.City StandardizedCity,
			   sr.State StandardizedState,
			   sr.ZipCode StandardizedZipCode,
			   sr.Country StandardizedCountry,
			   sr.CountryName StandardizedCountryName,
			   p.QuoteRequestLocationProductId,
			   p.QuoteLocationProductStatusId,
			   qrs2.QuoteRequestStatus QuoteLocationProductStatus, 
			   p.ProductFamily,
			   p.ProductType,
			   p.AccessType,
			   p.AccessType2,
			   p.DownloadCircuitSpeedinMbps,
			   p.UploadCircuitSpeedinMbps,	
			   p.CircuitSpeedUnit,
			   p.DisplaySpeed,
			   p.IpType,
			   p.IpQuantity,
			   case when p.ProductBillingType in ('RENTAL','PURCHASED') then NULL Else p.Term end Term,
			   p.ProductDesc,
			   p.ProductBillingType,
			   p.ProductVendor,
			   p.ProductCodeDesc,
			   p.ProductServiceLevelTier,
			   p.ProductDetail1,
			   p.RouterRequested,
			   p.RouterPartNumber,
			   p.RouterModel,
			   P.SimCarrierName,
			   p.ConversionType,
				p.MobilityPlan,
				p.MobilityDevice,
				p.SecondarySIM,
				p.SecondarySimCarrierName,
				p.OptionalServices
		FROM Quote.QuoteRequest qr
		JOIN Quote.QuoteRequestLocation l ON qr.QuoteRequestID = l.QuoteRequestID
		JOIN Quote.QuoteRequestLocationProduct p ON l.QuoteRequestLocationID = p.QuoteRequestLocationID	
		JOIN Quote.QuoteRequestStatus qrs ON qr.QuoteRequestStatusID = qrs.QuoteRequestStatusID
		JOIN Quote.QuoteRequestStatus qrs2 ON p.QuoteLocationProductStatusId = qrs2.QuoteRequestStatusID
		LEFT JOIN Addresses.StandardizationResponse sr ON l.QuoteRequestLocationID = sr.QuoteRequestLocationID 
		Where l.QuoteRequestLocationID = @QuoteRequestLocationID

												   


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
PRINT N'Altering [Quote].[SaveQuoteRequest]'
GO
ALTER           PROCEDURE [Quote].[SaveQuoteRequest]( 
	@SessionID              BIGINT = 0,  
	@ParentMacnum		    varchar(8),
	@GrandparentMacnum	    varchar(8) = NULL, 
	@OpportunityName	    varchar(100) = NULL,
	@SalesRepName			varchar(100) = NULL,
	@SolutionEngineerName   varchar(100) = NULL,
	@QuoteCustomerName		varchar(100) = NULL,
	@QuoteContactName		varchar(150) = NULL,
	@QuoteContactNumber		varchar(25) = NULL,
	@QuoteContactEmail		varchar(150) = NULL,
	@QuoteBusinessUnit		varchar(50) = NULL,
	@IsSpecialPricing		BIT = 0,	
	@OneIntake				BIT = 0,	
	@ExternalQuoteID		varchar(100) = NULL,
	@Environment			varchar(255) = NULL,
	@ExternalQuoteStatus	varchar(100) = NULL,
	@ExternalQuoteRequestNumber varchar(50) = NULL, 
	@UserEmail				varchar(255) = NULL,
	@Notes					varchar(255),
	@CompanyID				varchar(50) = NULL,
	@CurrencyType			VARCHAR(5) = 'USD',
	@AddressValidation		BIT = 0,
	@Locations			    [dbo].[QuoteLocations] READONLY,
	@Products			    [dbo].[QuoteLocationProducts] READONLY,
	@QuoteRequestID	        INT = NULL OUTPUT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'SaveQuoteRequest',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  12/22/2021	 130860      Ilya			  Quoting Middleware
   2.0		  07/26/2023	             JBromley		  Adding CompanyID
   3.0		  11/08/2023	             Matina			  Adding CurrencyType
   3.1		  03/19/2024	             Jbromley		  Expanding CompanyID
   3.2		  09/11/2024	 US#119328   LVardhave		  Added AddressValidation
   3.3		  01/17/2025	 US#132557   JBromley		  Added OneTake parameter
----
USE [Quoting]
GO

DECLARE	@return_value int,
		@ErrInfo varchar(max),
		@ReturnCode int,
		@PartnerRequestID INT  =1

EXEC	@return_value = [Quote].[SaveQuoteRequest]
		@SessionID = 0,
		@PartnerRequestID = @PartnerRequestID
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


	Declare @ProcessStatusID INT,
			@SourceID INT

	SELECT  @ProcessStatusID = s.QuoteRequestStatusID
	FROM Quote.QuoteRequestStatus s
	JOIN Quote.QuoteRequestStatusType t ON s.QuoteRequestStatusTypeID = t.QuoteRequestStatusTypeID
	Where t.QuoteRequestStatusType = 'Quote Request'
	and s.QuoteRequestStatus = 'Initiated'

	SELECT @SourceID = QuoteRequestSourceId
	FROM Quote.QuoteRequestSource
	Where QuoteRequestSource = 'CPQ'


	IF NOT EXISTS (SELECT 1
				   FROM Quote.QuoteRequest r
				   join Quote.QuoteRequestLocation l ON r.QuoteRequestID = l.QuoteRequestID
				   join quote.QuoteRequestLocationProduct p on p.QuoteRequestLocationID = l.QuoteRequestLocationID				   
				   join @Products pe ON p.ExternalQuoteLocationProductID = pe.graniteQuoteLocationProductID
				   Where r.ExternalQuoteID = @ExternalQuoteID
				   And datediff(mi,r.CreatedDate,getdate()) <=5)

		begin

			
			INSERT INTO Quote.QuoteRequest(QuoteRequestStatusID, 
										   QuoteRequestSourceId,
										   ParentMacnum,
										   GrandparentMacnum, 
										   OpportunityName,
										   SalesRepName,
										   SolutionEngineerName,
										   QuoteCustomerName,
										   QuoteContactName,
										   QuoteContactNumber,
										   QuoteContactEmail,
										   QuoteBusinessUnit,
										   ExternalQuoteID,
										   ExternalQuoteStatus,
										   Environment,
										   ExternalQuoteRequestNumber,
										   SpecialPricing,
										   UserEmail,										   
										   Notes,
										   CompanyID,
										   CurrencyType,
										   AddressValidation,
										   OneIntake
										   )
										values (@ProcessStatusID, 
										        @SourceID, 
												@ParentMacnum, 
												@GrandparentMacnum,
												@OpportunityName,
												@SalesRepName,
												@SolutionEngineerName,
												@QuoteCustomerName,
												@QuoteContactName,
											    @QuoteContactNumber,
										        @QuoteContactEmail,
												@QuoteBusinessUnit,
												@ExternalQuoteID,
											    @ExternalQuoteStatus,
												@Environment,
												@ExternalQuoteRequestNumber,
												@IsSpecialPricing,
												@UserEmail,
												@Notes,
												@CompanyID,
												@CurrencyType,
												@AddressValidation,
												@OneIntake
												)

				SET @QuoteRequestID = SCOPE_IDENTITY()


				INSERT INTO Quote.QuoteRequestLocation (QuoteRequestID,
													    GroupName,
														LocationName, 
														LocationAddress,
														City,
														[State],
														ZipCode,
														BuildingApt,
														FloorSuite,
														PhoneNumber,
														GLCode,
														StoreNumber,
														Macnum,
														Notes,
														BatchRequestRowID,
														GridConfirmed,
														CreatedDate)
								       SELECT @QuoteRequestID,
											 GroupName,
											 LocationName,
										     LocationAddress,
											 City,
											 State,
											 ZipCode,
											 BuildingApt,
											 FloorSuite,
											 PhoneNumber,
											 GLCode,
											 StoreNumber,
											 macnum,
											 Notes,
											 QuoteLocationID,
											 GridConfirmed,
											 getdate()
									   FROM @Locations
		
				 INSERT INTO Quote.QuoteRequestLocationProduct (QuoteRequestLocationID,
																QuoteLocationProductStatusId,
																ExternalQuoteLocationProductID, 
																ProductFamily,
																ProductType,
																AccessType,
																AccessType2,
																DownloadCircuitSpeedinMbps,
																UploadCircuitSpeedinMbps,	
																DisplaySpeed,
																IpQuantity,
																IpType,
																Term,
																RouterRequested,
																RouterModel,
																RouterPartNumber,
																ProductDesc,
																ProductServiceLevelTier,
																ProductVendor,
																ProductBillingType,
																ProductCodeDesc,
																IsSurcharge, 
																ProductDetail1,
																CreatedDate,
																SimCarrierName,
																ConversionType,
															    MobilityPlan,
															    MobilityDevice,
															    SecondarySIM,
																SecondarySimCarrierName,
															    OptionalServices )
									SELECT ql.QuoteRequestLocationID,
										   1,
										   p.graniteQuoteLocationProductID,
										   p.ProductFamily,
										   p.ProductType,
										   p.AccessType,
										   p.AccessType2,
										   p.DownloadCircuitSpeedinMbps,
										   p.UploadCircuitSpeedinMbps,
										   p.SpeedDisplay,
										   p.IpQuantity,
										   p.IpType,
										   p.term,
										   p.IsRouterRequested,
										   p.RouterModel,
										   p.RouterPartNumber,
										   p.ProductDesc,
										   p.ProductServiceLevelTier,
										   p.ProductVendor,
										   p.ProductBillingType,
										   p.ProductCodeDesc,
										   p.IsSurcharge,
										   p.ProductDetail1,
										   getdate(),
										   SimCarrierName,
										   p.ConversionType,
										   p.MobilityPlan,
										   p.MobilityDevice,
										   p.SecondarySIM,
										   p.SecondarySimCarrierName, 
										   p.OptionalServices
									FROM @Products p
									JOIN @Locations l on p.QuoteLocationID = l.QuoteLocationID
									JOIN Quote.QuoteRequestLocation ql ON l.QuoteLocationID = ql.BatchRequestRowID 
									Where ql.QuoteRequestID = @QuoteRequestID



				SELECT ql.QuoteRequestLocationID,
					   ql.LocationName,
					   ql.LocationAddress,
					   ql.BuildingApt,
					   ql.FloorSuite,
					   ql.City,
					   ql.State,
					   ql.ZipCode
				FROM Quote.QuoteRequestLocation QL
				Where ql.QuoteRequestID = @QuoteRequestID

        End -- INSERT
	      Else --Dupe Check
		     Begin
			  SET @QuoteRequestID = (SELECT top 1 r.QuoteRequestID
				   FROM Quote.QuoteRequest r
				   join Quote.QuoteRequestLocation l ON r.QuoteRequestID = l.QuoteRequestID
				   join quote.QuoteRequestLocationProduct p on p.QuoteRequestLocationID = l.QuoteRequestLocationID				   
				   join @Products pe ON p.ExternalQuoteLocationProductID = pe.graniteQuoteLocationProductID
				   Where r.ExternalQuoteID = @ExternalQuoteID
				   And datediff(mi,r.CreatedDate,getdate()) <=5)

			  set @ReturnCode = 7
			  End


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
