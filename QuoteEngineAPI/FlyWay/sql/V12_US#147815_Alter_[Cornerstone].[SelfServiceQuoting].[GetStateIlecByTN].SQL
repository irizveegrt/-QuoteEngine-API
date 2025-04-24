USE [CORNERSTONE]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER  PROCEDURE [SelfServiceQuoting].[GetStateIlecByTN] 
(@SessionID int = 0, 
 @POTsType				[SelfServiceQuoting].[A3POTsType] Readonly, 
@MachineName            VARCHAR(100) = NULL,  
@AppCorrelationID       VARCHAR(100) = 'InternalService.POTs',  
@ApplicationName        VARCHAR(100) = NULL,
@ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
@ReturnCode             INT   = 0 OUTPUT )

AS

/***********************************************************************************************************************************************************************************************
    Author		: Ilya Ryaboy
	Create date	: 5/17/2022
	ITPL		: Quoting Engine (A3)
	Description	: Returns Customer Details
	Example		: 
				  declare @POTsType [SelfServiceQuoting].[A3POTsType]
				  insert into @POTsType  (QuoteLocationProductID, TN) values (1,'9122341374')
				  EXEC [SelfServiceQuoting].[GetStateIlecByTN] @POTsType = @POTsType

				  

	** Change History ********
	**************************
	** Ver   Date	    ITPL		Author				Description
	** --   ---------  --------		-------				-----------------------------
	   2.0	 4/23/2025  US#147815   LVardhave           Added code to exclude ATT TN(Npanxx)
	
 ****************************************************************************************************************************************************************************************************/
	SET @ReturnCode = 0

	BEGIN
		BEGIN TRY

		CREATE TABLE #PimBridgeVendor (VendorID INT, CarrierID INT, VendorName varchar(255), Carrier varchar(255))

	INSERT INTO #PimBridgeVendor (VendorID, 
								  CarrierID,
								  VendorName,
								  Carrier)
	select  vendor_id,	
			carrier_id,
			vendor_name,
			carrier
	from openquery(Customer,'
							SELECT  br.vendor_id,
							 br.carrier_id,
							 pv.vendor_name,
							 lm.carrier
							FROM pim_vendorid_carrierid_brg br
							JOIN lm_carriers lm ON lm.carrier_id = br.carrier_id
							JOIN pim_vendor pv	ON pv.vendor_id = br.vendor_id 
							JOIN pim_vendor_product_type pvt ON pvt.vendor_product_type_id = pv.vendor_product_type_id
							WHERE pvt.vendor_product_type = ''POTS LOCAL'' 
							AND br.effective_end_date IS NULL
							AND pv.effective_end_date IS NULL
							AND lm.inactive_dt IS NULL
							ORDER BY carrier')c





		DECLARE @lQuoteDetail  SalesQuoteTableType

		INSERT INTO @lQuoteDetail (RowNum, WTN)
		SELECT QuoteLocationProductID,
			   TN
		FROM @POTsType

		
		SELECT t.QuoteLocationProductID,
			   t.TN,
			   fp.carrier_id,
			   isnull(lp.VendorName,lc.CARRIER) Carrier,
			   fp.StateCode,
			   npa.RATE_GROUP,
			   npa.USAGE_GROUP,
			   fp.OCN,
			   isnull(d.[Zone],1) DensityZone
		FROM @POTsType T
		LEFT JOIN GetNPANXXFootPrints(@lQuoteDetail) FP ON T.TN = FP.WTN
		Left join LM_CARRIERS lc ON fp.carrier_id = lc.CARRIER_ID
		left join LOCAL_PREQ_NPA npa ON SUBSTRING(t.tn,1,3) = npa.NPA and SUBSTRING(t.tn,4,3) = npa.NXX
		left join #PimBridgeVendor lp ON lc.CARRIER_ID = lp.CarrierID
		left join [LM_LERG_CLLI_DENSITY_ZONE] d ON fp.CLLI = d.CLLI
		WHERE NOT EXISTS(SELECT 1 FROM [SelfServiceQuoting].[Att_Npa_Nxx_Exclusion] Att WHERE LEFT(T.TN,6)  = Att.Npanxx AND InActive IS NULL)

	END TRY

		BEGIN CATCH
		DECLARE @ErrCode VARCHAR(100) =  CAST(ERROR_NUMBER() AS VARCHAR(100)),
				@ErrMessage VARCHAR(MAX),
				@SourceProcess VARCHAR(250) = OBJECT_SCHEMA_NAME(@@PROCID) + '.' + OBJECT_NAME(@@PROCID)  + '',
				@ErrSeverity VARCHAR(100) = CAST(ERROR_SEVERITY() AS VARCHAR),
				@ErrLine VARCHAR(10)= CAST(ERROR_LINE() AS VARCHAR),
				@ErrComment VARCHAR(1000),  
				@ErrDateTime DATETIME = GETDATE()
 	
		SET @ErrInfo = CAST(ERROR_MESSAGE()AS VARCHAR(MAX))

		EXEC Error.ErrorLogAdd 
				@SessionID = 0,  
				@ErrDateTime = @ErrDateTime, 
				@ErrCode =  @ErrCode,
				@ErrMessage = @ErrMessage,
				@UserPartyID = 0, 
				@SourceProcess =  @SourceProcess,
				@AppCorrelationID  = '',
				@MachineName = '',
				@ErrSeverity = @ErrSeverity,
				@ErrLine = @ErrLine,
				@ErrComment = @ErrComment,
				@ErrInfo  = @ErrInfo OUTPUT

			SET @ReturnCode= -1
	
			RETURN @ReturnCode

		END CATCH
	END; 
