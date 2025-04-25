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
PRINT N'Create OR Altering [Quote].[InternalService].[GetCMSDetailsByLocationProduct]'
GO
-- Alter procedure IE: create with parameters, headers and example

ALTER   PROCEDURE [InternalService].[GetCMSDetailsByLocationProduct]( 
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
   1.0		  12/21/2022     130860     Matina		      Added Guardian
   1.1		  02/10/2023			    James B			  Added Epik
   1.2		  03/22/2023				Matina			  Added VOIP - HBPX,SIP,ePots
   1.3		  04/13/2023				James B			  Set GDN Element Type to Managed Services
   1.4	      05/16/2023				Matina N		  ProduuctGroup added for Equipmenent and Voip
   1.5	      06/09/2023				Matina N		  Added VOC [Sprint 35] + CostCode
   1.7		  06/29/2023				James B			  Adding Edgeboot product
   1.8		  08/30/2023				James B			  Modify Epik to use Quote Request Prod Desc instead of Pim response
   2.0		  1/18/2023					Matina			  Epik Wireline
   2.1		  02/05/2024				James B			  Adding DIA with Edgeboot
   2.2		  03/15/2024				James B			  Modify BB Case statements from Distinct to TOP 1
   2.3		  03/27/2024				James B			  Update GDN to Map new Offering to Existing Cost
   2.3.1	  05/22/2024				James B			  Updatinged GDN Cost Mapping again for MNS
   2.3.2	  06/06/2024				James B			  Fixing Guardian to not return DIA
   3.0		  07/03/2024				Loukik V		  Added A3Access type column
   3.1		  09/16/2024				James B			  Updated Mobility for POD19 support
   3.2		  01/27/2025	Bug#127590	Loukik V		  Vendor coming null in Broadband.
   3.3        04/22/2025    US#149093   LoukikV       	  Added logic to return EPIK when POTs prequal.
----


exec [InternalService].[GetCMSDetailsByLocationProduct] @QuoteLocationProductID = 56516

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,CASE WHEN pr.ProductDesc = 'Modem' AND pr.VendorName <> 'Verizon' THEN  (SELECT TOP 1 prr.[AccessType] FROM Serviceability.PartnerResponseLocationProductDetail pll 
														 JOIN Quote.QuoteRequestLocationProduct qrr ON qrr.QuoteRequestLocationProductId = pll.QuoteLocationProductID
														  JOIN InternalService.PIMResponse prr ON pll.PartnerResponseLocationProductID = prr.PartnerResponseLocationProductID  
														   WHERE pll.QuoteLocationProductID = @QuoteLocationProductID AND prr.ProductDetail2 ='Monthly Service'
														   AND pll.PartnerResponseLocationProductID = pl.PartnerResponseLocationProductID)

					WHEN  pr.VendorName = 'Verizon'AND pr.ProductGroup = 'Fiber' THEN NULL 
					WHEN  pr.VendorName = 'Verizon'AND pr.AccessType = 'Line Share' THEN 'Lineshare' 
			        ELSE pr.[AccessType] 
			   END [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,CASE WHEN pr.ProductDesc = 'Modem' THEN  (SELECT TOP 1 prr.[ProductGroup] FROM Serviceability.PartnerResponseLocationProductDetail pll 
														 JOIN Quote.QuoteRequestLocationProduct qrr ON qrr.QuoteRequestLocationProductId = pll.QuoteLocationProductID
														  JOIN InternalService.PIMResponse prr ON pll.PartnerResponseLocationProductID = prr.PartnerResponseLocationProductID  
														   WHERE pll.QuoteLocationProductID = @QuoteLocationProductID AND prr.ProductDetail2 ='Monthly Service'
														   AND pll.PartnerResponseLocationProductID = pl.PartnerResponseLocationProductID)

			         ELSE pr.[ProductGroup] 
			   END [ProductGroup]
			  ,pr.[ProductDesc]
			  ,CASE WHEN pr.ProductDesc = 'Modem' OR pr.[ProductDetail2] IN('INSTALLATION','IP BLOCK') THEN NULL ELSE pr.[ProductDetail1] END [ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]
			  ,CASE WHEN [ProductDetail2] = 'IP BLOCK' THEN 'IP'
					WHEN [ProductDetail2] = 'Monthly Service' THEN 'Main Service'
					WHEN [ProductDetail2] = 'INSTALLATION' THEN 'Install'
					WHEN pr.ProductDesc = 'Modem' THEN 'Modem'
				END CMSProductElementType,
				'Access' CMSProductLayer,
				'Broadband' CMSProductType
			  ,CASE WHEN pr.ProductDesc = 'Modem' THEN  (SELECT TOP 1 ISNULL(ctt.MappedVendor, prr.VendorName)  FROM Serviceability.PartnerResponseLocationProductDetail pll 
														 JOIN Quote.QuoteRequestLocationProduct qrr ON qrr.QuoteRequestLocationProductId = pll.QuoteLocationProductID
														  JOIN InternalService.PIMResponse prr ON pll.PartnerResponseLocationProductID = prr.PartnerResponseLocationProductID  
														  LEFT JOIN InternalService.VendorMappedCostTerm ctt ON prr.VendorName = ctt.Vendor AND prr.ProductGroup = ctt.ProductGroup AND prr.AccessType= ctt.AccessType
														   WHERE pll.QuoteLocationProductID = @QuoteLocationProductID AND prr.ProductDesc = 'Modem'
														   AND pll.PartnerResponseLocationProductID = pl.PartnerResponseLocationProductID)
			        ELSE ISNULL(ct.MappedVendor, pr.VendorName) 
			    END VendorName 
			  ,CASE WHEN pr.ProductDesc = 'Modem' OR pr.[ProductDetail2] = 'IP BLOCK' THEN NULL ELSE [StateCode] END [StateCode]
			  ,[ProductCode]
			  ,pr.ProductCodeDesc
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,CASE WHEN [ProductDetail2] = 'IP BLOCK' THEN 'MTM' 
					WHEN [ProductDetail2] = 'INSTALLATION' THEN NULL
			  ELSE ISNULL(ct.DefaultCostTerm,  pr.[ContractTerm]) END [ContractTerm]
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,pl.[RateGroup]
			  ,pl.[UsageGroup]
			  ,[Fixed]
		FROM Serviceability.PartnerResponseLocationProductDetail pl 
		JOIN Quote.QuoteRequestLocationProduct qr ON qr.QuoteRequestLocationProductId = pl.QuoteLocationProductID
		JOIN InternalService.PIMResponse pr ON pl.PartnerResponseLocationProductID = pr.PartnerResponseLocationProductID
		LEFT JOIN InternalService.VendorMappedCostTerm ct ON pr.VendorName = ct.Vendor AND pr.ProductGroup = ct.ProductGroup AND pr.AccessType= ct.AccessType
		WHERE pl.QuoteLocationProductID = @QuoteLocationProductID
		AND qr.ProductType = 'Broadband'
		AND pr.HasError = 0

		UNION

	   SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,NULL [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,pr.ProductGroup [ProductGroup]
			  ,pr.[ProductDesc]
			  ,NULL [ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]
			  ,CASE WHEN [ProductDetail2] = 'IP BLOCK' THEN 'IP'
					WHEN [ProductDetail2] = 'Monthly Service' THEN 'Main Service'
					WHEN [ProductDetail2] = 'INSTALLATION' THEN 'Install'
					WHEN pr.ProductDesc = 'Modem' THEN 'Modem'
				END CMSProductElementType,
				'EQUIPMENT' CMSProductLayer,
				pr.ProductDesc CMSProductType
			  ,ISNULL(ct.MappedVendor, pr.VendorName) VendorName 
			  ,CASE WHEN pr.ProductDesc = 'Modem' OR pr.[ProductDetail2] = 'IP BLOCK' THEN NULL ELSE [StateCode] END [StateCode]
			  ,CASE WHEN pr.ProductType ='Equipment' THEN pr.CostCode ELSE pr.ProductCode END [ProductCode]
			  ,pr.ProductCodeDesc
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,CASE WHEN [ProductDetail2] = 'IP BLOCK' THEN 'MTM' 
					WHEN [ProductDetail2] = 'INSTALLATION' THEN NULL
			  ELSE ISNULL(ct.DefaultCostTerm,  pr.[ContractTerm]) END [ContractTerm]
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID
		LEFT JOIN InternalService.VendorMappedCostTerm ct ON pr.VendorName = ct.Vendor AND pr.ProductGroup = ct.ProductGroup AND pr.AccessType= ct.AccessType
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND qr.ProductType = 'Equipment'
		AND qr.ProductFamily <> 'VOIP'
		AND pr.HasError = 0


	UNION

SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,NULL [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,NULL [ProductGroup]
			  ,pr.[ProductDesc]
			  ,NULL [ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]			  
			  ,CASE WHEN (UPPER(pr.ProductDesc) = 'EPIK EDGE' AND pr.VendorName = 'EPIK') THEN                  -- For default EPIK records.
				      CASE WHEN pr.ProductDetail1 = 'DID - DATA BUNDLE' THEN 'Per Line'				            -- For default EPIK records.
					       ELSE 'Per Box' END														            -- For default EPIK records.											   
				      ELSE NULL																		            ---- For POTs records.															   
			   END CMSProductElementType			  												            
			  ,CASE WHEN (UPPER(pr.ProductDesc) = 'EPIK EDGE' AND pr.VendorName = 'EPIK') THEN 'Epik'           -- For default EPIK records.
					ELSE 'Voice'																	            ---- For POTs records.												 			  
			   END CMSProductLayer																	            
			  ,CASE WHEN (UPPER(pr.ProductDesc) = 'EPIK EDGE' AND pr.VendorName = 'EPIK') THEN 		            -- For default EPIK records.
				         CASE WHEN pr.ProductDetail1 = 'DID - DATA BUNDLE' THEN 'DID & Usage'                   -- For default EPIK records.
						      WHEN pr.ProductDetail1 = 'DEVICE' THEN '4PTL0/A'				                    -- For default EPIK records.
						      WHEN pr.ProductDetail1 = 'INDIVIDUAL CONNECTION' THEN 'Wireless Cost'             -- For default EPIK records.
						      WHEN pr.ProductDetail1 = 'STATIC IP' THEN 'Install'                               -- For default EPIK records.
						      ELSE pr.ProductDetail2 -- apply for Epik Wireline BB 					            -- For default EPIK records.
					     END																		            
					ELSE 'POTs'															                        ---- For POTs records.														
			   END CMSProductType
			  ,pr.VendorName VendorName 
			  ,pr.[StateCode]
			  ,[ProductCode]
			  ,pr.ProductCodeDesc
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  , pr.[ContractTerm] 
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND UPPER(qr.ProductType) = 'POTS'
		AND (pr.ProductDesc = 'Main Line' OR                                                                   ----For POTs records.			
			(UPPER(pr.ProductDesc) = 'EPIK EDGE' AND pr.VendorName = 'EPIK'))                                  -- For default EPIK records.
		AND pr.HasError = 0

		UNION

	    SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,NULL [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,NULL [ProductGroup]
			  ,pr.[ProductDesc]
			  ,NULL [ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]
			  ,'MANAGED SERVICES' CMSProductElementType
			  ,'Guardian' CMSProductLayer
			  ,NULL CMSProductType
			  ,'Granite' VendorName  
			  ,pr.[StateCode]
			  ,[ProductCode]
			  ,CASE WHEN pr.ProductCodeDesc LIKE 'Managed Network Services%' THEN 'Advanced Monitoring - Access'
					ELSE pr.ProductCodeDesc
			   END [ProductCodeDesc]
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,NULL [ContractTerm] 
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND qr.ProductType ='GUARDIAN'
		AND pr.ProductDesc <> 'DIA'
		AND pr.HasError = 0

		UNION

	    SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,NULL [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,NULL [ProductGroup]
			  ,qr.[ProductDesc]
			  ,NULL [ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]
			  ,CASE WHEN pr.ProductDetail1 = 'DID - DATA BUNDLE' THEN 'Per Line'
			   ELSE 'Per Box' END   CMSProductElementType
			  ,'Epik' CMSProductLayer
			  ,CASE WHEN pr.ProductDetail1 = 'DID - DATA BUNDLE' THEN 'DID & Usage'
					WHEN pr.ProductDetail1 = 'DEVICE' THEN '4PTL0/A'
					WHEN pr.ProductDetail1 = 'INDIVIDUAL CONNECTION' THEN 'Wireless Cost'
					WHEN pr.ProductDetail1 = 'STATIC IP' THEN 'Install'
					ELSE pr.ProductDetail2 -- apply for Epik Wireline BB
			    END CMSProductType
			  ,pr.VendorName VendorName  --Epik or BB vendorname
			  ,pr.[StateCode]
			  ,[ProductCode]
			  ,pr.ProductCodeDesc
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,pr.[ContractTerm] 
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND qr.ProductType ='EPIK'
		AND pr.HasError = 0

		UNION

	    SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,pr.AccessType [AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,pr.ProductGroup [ProductGroup]
			  ,pr.[ProductDesc]
			  ,pr.ProductDetail1 [ProductDetail1]
			  ,pr.ProductDetail2 [ProductDetail2]
			  ,[ProductDetail3]
			  ,NULL CMSProductElementType
			  ,NULL CMSProductLayer
			  ,NULL CMSProductType
			  , pr.VendorName VendorName  
			  ,pr.[StateCode]
			  ,CASE WHEN pr.ProductType ='Equipment' THEN pr.CostCode ELSE pr.ProductCode END [ProductCode]
			  ,pr.ProductCodeDesc
			  ,pr.ProductAlias [ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,pr.[ContractTerm] 
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND (qr.ProductFamily ='VOIP' OR qr.ProductType='VOC')
		AND pr.HasError = 0

		UNION

		SELECT  qr.QuoteRequestLocationProductId,
				qr.QuoteRequestLocationID,
				[ResponseId]
				,[HasError]
				,[RowError]
				,pr.[PartnerResponseLocationProductID]
				,pr.PIMResponseId
				,[Currency]
				,[Price]
				,[PimProductPricingID]
				,pr.[ProductFamily]
				,pr.[ProductType]
				,pr.[AccessType]
				,qr.AccessType [A3AccessType]
				,[ProductGroup]
				,pr.[ProductDesc]
				,NULL [ProductDetail1]
				,[ProductDetail2]
				,[ProductDetail3]
				,pr.ProductDetail1 CMSProductElementType
				,'Mobility' CMSProductLayer
				,CASE WHEN pr.[AccessType] = 'Cellular' THEN 'Wireless Voice & Data' 
					  WHEN pr.AccessType = 'M2M/Iot' AND pr.ProductDesc = 'Wireless Broadband' THEN pr.ProductDesc
					ELSE 'Wireless Data' END CMSProductType
				,CASE WHEN pr.VendorName = 'POD19WBB' THEN 'POD19' ELSE pr.VendorName END VendorName
				,pr.[StateCode]
				,[ProductCode]
				,pr.ProductCodeDesc
				,[ProductAlias]
				,NULL AS [Country]
				,pr.[IpQuantity]
				,[DownloadSpeedInKbps]
				,[UploadSpeedInKbps]
				,pr.[ContractTerm] 
				,[ServiceLevelTier]
				,[CostLevelTier]
				,[VolumeTier]
				,pr.[Market]
				,[DataPlan]
				,NULL
				,NULL
				,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND qr.ProductType ='MOBILITY'
		AND pr.HasError = 0

		UNION

		SELECT qr.QuoteRequestLocationProductId,
			   qr.QuoteRequestLocationID,
			   [ResponseId]
			  ,[HasError]
			  ,[RowError]
			  ,pr.[PartnerResponseLocationProductID]
			  ,pr.PIMResponseId
			  ,[Currency]
			  ,[Price]
			  ,[PimProductPricingID]
			  ,pr.[ProductFamily]
			  ,pr.[ProductType]
			  ,pr.[AccessType]
			  ,qr.AccessType [A3AccessType]
			  ,[ProductGroup]
			  ,pr.[ProductDesc]
			  ,pr.[ProductDetail1]
			  ,[ProductDetail2]
			  ,[ProductDetail3]
			  ,CASE WHEN pr.ProductDetail1 = 'Device' THEN pr.ProductDetail1
				ELSE null 
				END CMSProductElementType 
			  ,CASE WHEN pr.ProductDetail1 = 'Device' THEN 'Equipment'
				WHEN pr.ProductDetail1 = 'Managed Services' THEN 'Access'
			  END CMSProductLayer
			  ,NULL CMSProductType
			  ,pr.[VendorName]  
			  ,pr.[StateCode]
			  ,[ProductCode]
			  ,pr.ProductCodeDesc
			  ,[ProductAlias]
			  ,NULL AS [Country]
			  ,pr.[IpQuantity]
			  ,[DownloadSpeedInKbps]
			  ,[UploadSpeedInKbps]
			  ,NULL [ContractTerm] 
			  ,[ServiceLevelTier]
			  ,[CostLevelTier]
			  ,[VolumeTier]
			  ,pr.[Market]
			  ,[DataPlan]
			  ,NULL
			  ,NULL
			  ,[Fixed]
		FROM Quote.QuoteRequestLocationProduct qr 
		JOIN InternalService.PIMResponse pr ON qr.QuoteRequestLocationProductId = pr.QuoteLocationProductID		
		WHERE qr.QuoteRequestLocationProductId = @QuoteLocationProductID
		AND (qr.ProductType ='Edgeboot' or qr.ProductType = 'DIA')
		AND pr.HasError = 0
		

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
