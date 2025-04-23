-- US # 113141 - Serviceability API: BB Prequal Updates - Fairpoint and Consolidated.Added MaxDownload, MaxUpload Column for saving Fairpoint and Consolidated.

USE [Quoting]
GO

----------------------------------------------------------------

-- Step1 :
-- Drop Stored Procedure - [Quoting].[Serviceability].[SaveConnectBaseResponses]

IF EXISTS (SELECT * FROM SYS.OBJECTS 
           WHERE object_id = OBJECT_ID(N'[Quoting].[Serviceability].[SaveConnectBaseResponses]'))
   BEGIN
       DROP PROCEDURE [Serviceability].[SaveConnectBaseResponses]
	   PRINT 'Step 1 - Complete.'
   END
GO

----------------------------------------------------------------

-- Step2 :
-- Drop Stored Procedure - [Quoting].[Serviceability].[SaveBuildingSilverResponse]

IF EXISTS (SELECT * FROM SYS.OBJECTS 
           WHERE object_id = OBJECT_ID(N'[Quoting].[Serviceability].[SaveBuildingSilverResponse]'))
   BEGIN
       DROP PROCEDURE [Serviceability].[SaveBuildingSilverResponse]
	   PRINT 'Step 2 - Complete.'
   END
GO

----------------------------------------------------------------

-- Step3 :
-- Drop user Defined Table Type - [Serviceability].[BuildingSilver]

IF EXISTS (SELECT * FROM SYS.TYPES WHERE name = 'BuildingSilver' AND SCHEMA_ID = SCHEMA_ID('Serviceability'))
   BEGIN
       DROP TYPE [Serviceability].[BuildingSilver]
	   PRINT 'Step 3 - Complete.'
   END
GO

----------------------------------------------------------------


-- Step4 :
-- Create User Defined Table - [Serviceability].[BuildingSilver] with additional new Column => BuildingName

IF NOT EXISTS (SELECT * FROM SYS.TYPES WHERE name = 'BuildingSilver' AND SCHEMA_ID = SCHEMA_ID('Serviceability'))
	BEGIN  
		CREATE TYPE [Serviceability].[BuildingSilver] AS TABLE(
				[RequestID] [int] NOT NULL,
				[QuoteLocationID] [int] NOT NULL,
				[ProductType] [varchar](25) NOT NULL,
				[Address] [varchar](150) NULL,
				[City] [varchar](50) NULL,
				[State] [varchar](2) NULL,
				[ZipCode] [varchar](10) NULL,
				[MsaName] [varchar](255) NULL,
				[Latitude] [decimal](9, 6) NULL,
				[Longitude] [decimal](9, 6) NULL,
				[BuildingCategory] [varchar](255) NULL,
				[NetworkBuildStatus] [varchar](255) NULL,
				[BuildingConnectionStatus] [varchar](255) NULL,
				[ClliCode] [varchar](50) NULL,
				[LataName] [varchar](50) NULL,
				[AccessMedia] [varchar](100) NULL,
				[Provider] [varchar](100) NULL,
				[CustomProduct] [varchar](100) NULL,
				[NPA] [varchar](3) NULL,
				[NXX] [varchar](3) NULL,
				[BuildingSilverUniqueKey] [varchar](255) NULL,
				[BuildingSilverLocationID] [varchar](255) NULL,
				[GraniteProductFamily] [varchar](100) NULL,
				[GraniteProductType] [varchar](100) NULL,
				[GraniteProductDescription] [varchar](100) NULL,
				[GraniteProductGroup] [varchar](100) NULL,
				[GraniteProductDetail1] [varchar](256) NULL,
				[GraniteProductDetail2] [varchar](256) NULL,
				[GraniteProductDetail3] [varchar](256) NULL,
				[GraniteAccessType] [varchar](100) NULL,
				[GraniteVendor] [varchar](100) NULL,
				[GraniteSpeed] [varchar](100) NULL,
				[GraniteSpeedUnit] [varchar](100) NULL,
				[BuildingName] [varchar](255) NULL,
				[ReadFlag] [varchar](1) NULL,
				[GridLevelTier] [varchar](50) NULL,
				[MaxDownload] [decimal](10, 2) NULL,
				[MaxUpload] [decimal](10, 2) NULL
			)


		PRINT 'Step 4 - Complete.'
 END
GO

-- Step5 :
-- Create Stored Procedure - [Serviceability].[SaveBuildingSilverResponse] 

USE [Quoting]
GO
/****** Object:  StoredProcedure [Serviceability].[SaveBuildingSilverResponse]    Script Date: 4/14/2025 11:49:46 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [Serviceability].[SaveBuildingSilverResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[BuildingSilver] READONLY, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'SaveBuildingSilver',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  4/12/2022	     130860      Ilya			  Quoting Middleware
   2.0		  12/05/2022	 36186       AEboh			  Capture buildingname
														  Default readflag to 't' for Granite GRID and GRID - E Products
   3.0		  6/26/2024	     US#89017    LVardhave		  Added column to capture GridLevelTier
   3.1		  2/26/2025	     BG#140666   JBromley		  Updating insert to be based on product type of the quote from the api
   3.2		  4/11/2025	     US#113141   LVardhave		  Added MaxUpload and MaxDownload column for Consolidated and Fairpoint providers.
   3.3		  4/23/2025	     BG#150534   JBromley		  Remove Speed Calculation
----
USE [Quoting]
GO

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		Declare @InitiatedStatus INT

		SELECT @InitiatedStatus = ProcessStatusID
		FROM Serviceability.PartnerProcessStatus
		Where ProcessStatus = 'Completed'


			INSERT INTO [Serviceability].[PartnerResponse] (ResponseProcessStatusID,
															PartnerRequestID,
															--PartnerMessage,
															CreatedDate)

												select DISTINCT
													   @InitiatedStatus,
													   RequestID,	
													  -- ResponseStatus, 
														getdate()
												from @ResponseDetails

					--	SET @PartnerResponseID = SCOPE_IDENTITY()


					update p
					set p.LocationServiceStatus = rd.BuildingConnectionStatus,
						p.Address = rd.Address,
						p.City = rd.City,
						p.State = rd.State,
						p.Zip = rd.ZipCode,
						p.Latitude = rd.Latitude,
						p.Longitude = rd.Longitude,
						p.MsaName = rd.MsaName,
						p.BuildingCategory = rd.BuildingCategory,
						p.NetworkBuildStatus = rd.NetworkBuildStatus,
						p.BuildingSilverUniqueKey = rd.BuildingSilverUniqueKey,
						p.BuildingSilverLocationID = rd.BuildingSilverLocationID,
						p.ApiIndicator = 'BuildingSilver',
						p.GridLevelTier = rd.GridLevelTier
					from [Serviceability].[PartnerResponseLocationProductDetail] p
					join Quote.QuoteRequestLocationProduct lp ON p.QuoteLocationProductID = lp.QuoteRequestLocationProductId
					join @ResponseDetails rd ON lp.QuoteRequestLocationID = rd.QuoteLocationID and rd.GraniteVendor = p.GraniteVendor and rd.GraniteProductGroup = p.GraniteProductGroup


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
																						  ,DownloadSpeed
																						  ,UploadSpeed
																						  )




																					SELECT  r.QuoteRequestLocationProductId
																						  ,[NPA] + [NXX]
																						  ,[Address]
																						  ,[City]
																						  ,[State]
																						  ,[ZipCode]
																						  ,isnull(d.ReadFlag,'f') 
																						  ,BuildingConnectionStatus
																						  ,[Provider]
																						  ,AccessMedia
																						  ,r.ProductType -- 'Broadband'		
																						  ,CustomProduct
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
																						  ,null
																						  ,GETDATE()
																						  ,NULL
																						  ,'Pass'
																						  ,Latitude
																						  ,Longitude
																						  ,ClliCode
																						  ,LataName
																						  ,[BuildingCategory]
																						  ,[MsaName]
																						  ,[NetworkBuildStatus]
																						  ,[BuildingSilverUniqueKey]
																						  ,[BuildingSilverLocationID]
																						  ,[BuildingName]
																						  ,'BuildingSilver'
																						  ,[GridLevelTier]
																						  ,[MaxDownload]
																						  ,[MaxUpload]
																					FROM @ResponseDetails d
																					join Quote.QuoteRequestLocationProduct r ON r.QuoteRequestLocationID = d.QuoteLocationID
																					Where UPPER(r.ProductType) = d.ProductType
																					AND NOT EXISTS (SELECT QuoteLocationProductID, GraniteVendor, GraniteAccessType
																									FROM [Serviceability].[PartnerResponseLocationProductDetail] s
																									Where s.QuoteLocationProductID = r.QuoteRequestLocationProductId
																									and s.GraniteVendor = d.GraniteVendor and s.GraniteProductGroup = d.GraniteProductGroup)


													insert into [Serviceability].[PartnerResponseLocationProductLink] (PartnerResponseLocationProductID, PartnerResponseID)
													SELECT  p.PartnerResponseLocationProductID,
															r.PartnerResponseId
													FROM @ResponseDetails d
													JOIN [Serviceability].[PartnerResponse] r on r.PartnerRequestID = d.RequestID
													join Quote.QuoteRequestLocationProduct rr ON rr.QuoteRequestLocationID = d.QuoteLocationID
													JOIN [Serviceability].[PartnerResponseLocationProductDetail] p ON rr.QuoteRequestLocationProductId = p.QuoteLocationProductID and p.GraniteVendor = d.GraniteVendor and p.GraniteAccessType = d.GraniteAccessType
													where  NOT EXISTS (select l.PartnerResponseLocationProductID
																	   FROM [Serviceability].[PartnerResponseLocationProductDetail] s
																	   join [Serviceability].[PartnerResponseLocationProductLink] l ON s.PartnerResponseLocationProductID = l.[PartnerResponseLocationProductID]
																	   Where s.QuoteLocationProductID = rr.QuoteRequestLocationProductId
																	   and s.GraniteVendor = d.GraniteVendor and s.GraniteProductGroup = d.GraniteProductGroup)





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
PRINT 'Step 5 - Complete.'
GO


-- Step6 :
-- Create Stored Procedure - [Serviceability].[SaveConnectBaseResponses] 

USE [Quoting]
GO
/****** Object:  StoredProcedure [Serviceability].[SaveConnectBaseResponses]    Script Date: 4/14/2025 11:47:18 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [Serviceability].[SaveConnectBaseResponses](
    @SessionID BIGINT = 0,
    @NetworkIntelligenceResponseDetails [Serviceability].[NetworkIntelligence] READONLY,
    @BuildingSilverResponseDetails [Serviceability].[BuildingSilver] READONLY,
    @MachineName VARCHAR(100) = NULL,
    @AppCorrelationID VARCHAR(100) = 'SaveConnectBaseResponses',
    @ApplicationName VARCHAR(100) = NULL,
    @ErrInfo VARCHAR(MAX) = NULL OUTPUT,
    @ReturnCode INT = 0 OUTPUT
)
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		10/11/2024			        JBromley		  Quoting Middleware
----
USE [Quoting]
GO

*********************************************************************************/

BEGIN
    SET NOCOUNT ON;
    DECLARE @NetworkIntelligenceErrInfo VARCHAR(MAX);
    DECLARE @BuildingSilverErrInfo VARCHAR(MAX);
    DECLARE @NetworkIntelligenceReturnCode INT;
    DECLARE @BuildingSilverReturnCode INT;

    BEGIN TRY
        -- Call SaveNetworkIntelligenceResponse
        EXEC [Serviceability].[SaveNetworkIntelligenceResponse]
            @SessionID = @SessionID,
            @ResponseDetails = @NetworkIntelligenceResponseDetails,
            @MachineName = @MachineName,
            @AppCorrelationID = @AppCorrelationID,
            @ApplicationName = @ApplicationName,
            @ErrInfo = @NetworkIntelligenceErrInfo OUTPUT,
            @ReturnCode = @NetworkIntelligenceReturnCode OUTPUT;

        -- Check for errors in SaveNetworkIntelligenceResponse
        IF @NetworkIntelligenceReturnCode <> 0
        BEGIN
            SET @ErrInfo = @NetworkIntelligenceErrInfo;
            SET @ReturnCode = @NetworkIntelligenceReturnCode;
            RETURN;
        END

        -- Call SaveBuildingSilverResponse
        EXEC [Serviceability].[SaveBuildingSilverResponse]
            @SessionID = @SessionID,
            @ResponseDetails = @BuildingSilverResponseDetails,
            @MachineName = @MachineName,
            @AppCorrelationID = @AppCorrelationID,
            @ApplicationName = @ApplicationName,
            @ErrInfo = @BuildingSilverErrInfo OUTPUT,
            @ReturnCode = @BuildingSilverReturnCode OUTPUT;

        -- Check for errors in SaveBuildingSilverResponse
        IF @BuildingSilverReturnCode <> 0
        BEGIN
            SET @ErrInfo = @BuildingSilverErrInfo;
            SET @ReturnCode = @BuildingSilverReturnCode;
            RETURN;
        END

        -- If both calls are successful
        SET @ReturnCode = 0;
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
PRINT 'Step 6 - Complete.'
GO
