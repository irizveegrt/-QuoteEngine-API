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
PRINT N'Creating types'
GO
CREATE TYPE [Serviceability].[VerizonV2Prequal] AS TABLE
(
[RequestID] [int] NOT NULL,
[QuoteLocationProductID] [int] NOT NULL,
[ErrorMessage] [varchar] (500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[Address] [varchar] (150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[houseNumber] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[houseNumberSuffix] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[streetPrefix] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[streetName] [varchar] (150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[streetSuffix] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[Thoroughfare] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[unitType] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[unitValue] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[elevationType] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[elevationValue] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[structureType] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[structureValue] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[City] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[State] [varchar] (2) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[ZipCode] [varchar] (10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[MessageID] [varchar] (40) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[InteractionDate] [datetime] NULL,
[CompanyCode] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[ExistingFIOSCustomerIndicator] [bit] NULL,
[FttiCapableIndicator] [bit] NULL,
[broadbandQualifiedProduct] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[maximumDownloadSpeed] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[maximumUploadSpeed] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductFamily] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductGroup] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteAccessType] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteVendor] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[PrequalStatus] [bit] NULL,
[Notes] [varchar] (255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL
)
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Creating [Serviceability].[SaveVerizonV2PrequalResponse]'
GO



CREATE OR ALTER PROCEDURE [Serviceability].[SaveVerizonV2PrequalResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[VerizonV2Prequal] READONLY, 
	@AlternativeAddress		[Serviceability].[AlternatePrequalAddress] READONLY,	
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Verizon V2 API',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  05/02/2025	US#141774   JBromley		  Quoting Middleware
----
USE [Quoting]
GO

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY

		Declare @InitiatedStatus INT
		DECLARE @PrequalStatus BIT
		DECLARE @StreetName VARCHAR(150)

		SELECT @InitiatedStatus = ProcessStatusID
		FROM Serviceability.PartnerProcessStatus
		Where ProcessStatus = 'Completed'

		SELECT @PrequalStatus = PrequalStatus,
			   @StreetName = streetName
		FROM @ResponseDetails
	 
		INSERT INTO [Serviceability].[PartnerResponse] (ResponseProcessStatusID,
														PartnerRequestID,
														PartnerMessage,
														CreatedDate)

											select DISTINCT
													@InitiatedStatus,
													RequestID,	
													ErrorMessage, 
													getdate()
											from @ResponseDetails

		IF @PrequalStatus = 0 AND (@StreetName IS NULL OR @StreetName = '')
			INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																					,[Address]
																					,[houseNumber]
																					,[houseNumberSuffix]
																					,[streetPrefix]
																					,[streetName]
																					,[streetSuffix]
																					,[Thoroughfare]
																					,[unitType]
																					,[unitValue]
																					,[elevationType]
																					,[elevationValue]
																					,[structureType]
																					,[structureValue]
																					,[City]
																					,[State]
																					,[Zip]
																					,[ReadFlag]
																					,[ProviderName]																					
																					,[GraniteProductFamily]
																					,[GraniteProductGroup]
																					,[GraniteAccessType]
																					,[GraniteVendor]
																					,[ProductName]
																					,[ProductType]
																					,[Notes]
																					,[CreatedDate]
																					,[PrequalResults]
																					,[PrequalStatus]
																					,[PrequalFailInd]
																					,[InactiveDate]
																					,DownloadSpeed
																					,UploadSpeed
																					,ApiIndicator)

																			SELECT  d.QuoteLocationProductId
																					,sr.Address1
																					,sr.HouseNumber
																					,''
																					,sr.PreDirection
																					,sr.StreetName
																					,sr.StreetSuffix
																					,''
																					,sr.SuiteName
																					,sr.SuiteNumber
																					,''
																					,''
																					,''
																					,''
																					,sr.City
																					,sr.State
																					,sr.ZipCode
																					,'f'--[ReadFlag]	
																					,d.GraniteVendor
																					,d.GraniteProductFamily
																					,d.[GraniteProductGroup]
																					,d.[GraniteAccessType]
																					,d.[GraniteVendor]
																					,'Broadband'
																					,d.broadbandQualifiedProduct
																					,d.Notes
																					,GETDATE()
																					,''
																					,'Fail' -- Prequal Status
																					,1 -- Prequal Fail Ind
																					,GETDATE() -- Inactive Date
																					,NULL
																					,NULL
																					,'VerizonV2'
																			FROM @ResponseDetails d
																			JOIN Quote.QuoteRequestLocationProduct qlp ON qlp.QuoteRequestLocationProductId = d.QuoteLocationProductID
																			JOIN Quote.QuoteRequestLocation qrl ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
																			JOIN Addresses.StandardizationResponse sr ON sr.QuoteRequestLocationID = qrl.QuoteRequestLocationID
		ELSE
			INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																					,[Address]
																					,[houseNumber]
																					,[houseNumberSuffix]
																					,[streetPrefix]
																					,[streetName]
																					,[streetSuffix]
																					,[Thoroughfare]
																					,[unitType]
																					,[unitValue]
																					,[elevationType]
																					,[elevationValue]
																					,[structureType]
																					,[structureValue]
																					,[City]
																					,[State]
																					,[Zip]
																					,[ReadFlag]
																					,[ProviderName]																					
																					,[GraniteProductFamily]
																					,[GraniteProductGroup]
																					,[GraniteAccessType]
																					,[GraniteVendor]
																					,[ProductName]
																					,[ProductType]
																					,[Notes]
																					,[CreatedDate]
																					,[PrequalResults]
																					,[PrequalStatus]
																					,[PrequalFailInd]
																					,[InactiveDate]
																					,DownloadSpeed
																					,UploadSpeed
																					,ApiIndicator)

																			SELECT  d.QuoteLocationProductId
																					,d.[Address]
																					,d.[houseNumber]
																					,d.[houseNumberSuffix]
																					,d.[streetPrefix]
																					,d.[streetName]
																					,d.[streetSuffix]
																					,d.[Thoroughfare]
																					,d.[unitType]
																					,d.[unitValue]
																					,d.[elevationType]
																					,d.[elevationValue]
																					,d.[structureType]
																					,d.[structureValue]
																					,d.[City]
																					,d.[State]
																					,d.[ZipCode]
																					,'f'--[ReadFlag]	
																					,d.GraniteVendor
																					,d.GraniteProductFamily
																					,d.[GraniteProductGroup]
																					,d.[GraniteAccessType]
																					,d.[GraniteVendor]
																					,'Broadband'
																					,d.broadbandQualifiedProduct
																					,d.Notes
																					,GETDATE()
																					,'MaxDownload:' + d.maximumDownloadSpeed + ' MaxUpload:' + d.maximumUploadSpeed
																					,CASE WHEN d.PrequalStatus = 0 THEN 'Fail' ELSE 'Pass' END -- Prequal Status
																					,CASE WHEN d.PrequalStatus = 0 THEN 1 ELSE 0 END -- Prequal Fail Ind
																					,CASE WHEN d.PrequalStatus = 0 THEN GETDATE() ELSE '' END -- Inactive Date
																					,[Serviceability].[fnGetDecimalSpeed](d.maximumDownloadSpeed)
																					,[Serviceability].[fnGetDecimalSpeed](d.maximumUploadSpeed) 
																					,'VerizonV2'
																			FROM @ResponseDetails d


		insert into [Serviceability].[PartnerResponseLocationProductLink] (PartnerResponseLocationProductID, PartnerResponseID)
		SELECT  p.PartnerResponseLocationProductID,
				r.PartnerResponseId
		FROM @ResponseDetails d
		JOIN [Serviceability].[PartnerResponse] r on r.PartnerRequestID = d.RequestID						
		JOIN [Serviceability].[PartnerResponseLocationProductDetail] p ON d.QuoteLocationProductID = p.QuoteLocationProductID 
																		and p.GraniteVendor = d.GraniteVendor and p.GraniteProductGroup = d.GraniteProductGroup
																		AND p.ApiIndicator = 'VerizonV2'

		insert into Serviceability.PartnerResponseLocationAlternateAddress (QuoteRequestLocationProductID,
																			Vendor
																			,[Address]
																			,[houseNumber]
																			,[houseNumberSuffix]
																			,[streetPrefix]
																			,[streetName]
																			,[streetSuffix]
																			,[Thoroughfare]
																			,[unitType]
																			,[unitValue]
																			,[elevationType]
																			,[elevationValue]
																			,[structureType]
																			,[structureValue]
																			,[rangeStartNumber]
																			,[rangeEndNumber]
																			,[rangeSideType]
																			,[City]
																			,[State]
																			,[ZipCode])

																select	QuoteLocationProductID,
																			'Verizon'
																			,[Address]
																			,[houseNumber]
																			,[houseNumberSuffix]
																			,[streetPrefix]
																			,[streetName]
																			,[streetSuffix]
																			,[Thoroughfare]
																			,[unitType]
																			,[unitValue]
																			,[elevationType]
																			,[elevationValue]
																			,[structureType]
																			,[structureValue]
																			,[rangeStartNumber]
																			,[rangeEndNumber]
																			,[rangeSideType]
																			,[City]
																			,[State]
																			,[ZipCode]
																from @AlternativeAddress
	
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
PRINT N'Altering [Serviceability].[SaveVerizonPrequalResponse]'
GO



CREATE OR ALTER PROCEDURE [Serviceability].[SaveVerizonPrequalResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[VerizonPrequal] READONLY, 
	@AlternativeAddress		[Serviceability].[AlternatePrequalAddress] READONLY,	
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Verizon API',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  12/22/2021	 130860      Ilya			  Quoting Middleware
   2.0		  05/06/2025	 US#141774   JBromley		  Updating SPROC Structure, removing updates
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
														PartnerMessage,
														CreatedDate)

											SELECT DISTINCT
													@InitiatedStatus,
													RequestID,	
													ErrorMessage, 
													GETDATE()
											FROM @ResponseDetails


		INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																				,[Address]
																				,[houseNumber]
																				,[houseNumberSuffix]
																				,[streetPrefix]
																				,[streetName]
																				,[streetSuffix]
																				,[Thoroughfare]
																				,[unitType]
																				,[unitValue]
																				,[elevationType]
																				,[elevationValue]
																				,[structureType]
																				,[structureValue]
																				,[rangeStartNumber]
																				,[rangeEndNumber]
																				,[rangeSideType]
																				,[City]
																				,[State]
																				,[Zip]
																				,[ReadFlag]
																				,[ProviderName]
																				,[ProductName]																						
																				,[ProductType]																						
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
																				,[InactiveDate]
																				,DownloadSpeed
																				,UploadSpeed
																				,ApiIndicator)




																		SELECT  QuoteLocationProductId
																				,[Address]
																				,[houseNumber]
																				,[houseNumberSuffix]
																				,[streetPrefix]
																				,[streetName]
																				,[streetSuffix]
																				,[Thoroughfare]
																				,[unitType]
																				,[unitValue]
																				,[elevationType]
																				,[elevationValue]
																				,[structureType]
																				,[structureValue]
																				,[rangeStartNumber]
																				,[rangeEndNumber]
																				,[rangeSideType]
																				,[City]
																				,[State]
																				,[ZipCode]
																				,'f'--[ReadFlag]	
																				,'Verizon'
																				,'Broadband'																																											 
																				,d.broadbandQualifiedProduct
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
																				,case when d.ExactMatchAddressIndicator = 1 then 'Exact Address' else 'Not Exact Address Match' end
																				,GETDATE()
																				,'MaxDownload:' + d.maximumDownloadSpeed + ' MaxUpload:' + d.maximumUploadSpeed
																				,case when isnull(FttiCapableIndicator,0) = 0 and isnull(DslCapableIndicator,0) = 0 then 'Fail' else 'Pass' END
																				,case when isnull(FttiCapableIndicator,0) = 0 and isnull(DslCapableIndicator,0) = 0 then GETDATE() else NULL end
																				,[Serviceability].[fnGetDecimalSpeed](d.maximumDownloadSpeed)
																				,[Serviceability].[fnGetDecimalSpeed](d.maximumUploadSpeed) 
																				,'Verizon'
																		FROM @ResponseDetails d																					
																		where NOT EXISTS (SELECT QuoteLocationProductID, GraniteVendor, GraniteAccessType
																						FROM [Serviceability].[PartnerResponseLocationProductDetail] s
																						Where s.QuoteLocationProductID = d.QuoteLocationProductID
																						and s.GraniteVendor = d.GraniteVendor and s.GraniteProductGroup = d.GraniteProductGroup
																						and s.GraniteAccessType = d.GraniteAccessType)


		insert into [Serviceability].[PartnerResponseLocationProductLink] (PartnerResponseLocationProductID, PartnerResponseID)
		SELECT  p.PartnerResponseLocationProductID,
				r.PartnerResponseId
		FROM @ResponseDetails d
		JOIN [Serviceability].[PartnerResponse] r on r.PartnerRequestID = d.RequestID						
		JOIN [Serviceability].[PartnerResponseLocationProductDetail] p ON d.QuoteLocationProductID = p.QuoteLocationProductID 
																		and p.GraniteVendor = d.GraniteVendor and p.GraniteProductGroup = d.GraniteProductGroup
		where  NOT EXISTS (select l.PartnerResponseLocationProductID
							FROM [Serviceability].[PartnerResponseLocationProductDetail] s
							join [Serviceability].[PartnerResponseLocationProductLink] l ON s.PartnerResponseLocationProductID = l.[PartnerResponseLocationProductID]
							Where s.QuoteLocationProductID = d.QuoteLocationProductID
							and s.GraniteVendor = d.GraniteVendor and s.GraniteProductGroup = d.GraniteProductGroup)
			
		insert into Serviceability.PartnerResponseLocationAlternateAddress (QuoteRequestLocationProductID,
																			Vendor
																			,[Address]
																			,[houseNumber]
																			,[houseNumberSuffix]
																			,[streetPrefix]
																			,[streetName]
																			,[streetSuffix]
																			,[Thoroughfare]
																			,[unitType]
																			,[unitValue]
																			,[elevationType]
																			,[elevationValue]
																			,[structureType]
																			,[structureValue]
																			,[rangeStartNumber]
																			,[rangeEndNumber]
																			,[rangeSideType]
																			,[City]
																			,[State]
																			,[ZipCode])

																select	QuoteLocationProductID,
																			'Verizon'
																			,[Address]
																			,[houseNumber]
																			,[houseNumberSuffix]
																			,[streetPrefix]
																			,[streetName]
																			,[streetSuffix]
																			,[Thoroughfare]
																			,[unitType]
																			,[unitValue]
																			,[elevationType]
																			,[elevationValue]
																			,[structureType]
																			,[structureValue]
																			,[rangeStartNumber]
																			,[rangeEndNumber]
																			,[rangeSideType]
																			,[City]
																			,[State]
																			,[ZipCode]
																from @AlternativeAddress
	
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
