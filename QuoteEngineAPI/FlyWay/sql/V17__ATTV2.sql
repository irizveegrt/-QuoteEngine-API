USE [Quoting]
GO
/****** Object:  StoredProcedure [Serviceability].[SaveATTPrequalResponse]    Script Date: 5/12/2025 10:18:49 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

DROP PROCEDURE [Serviceability].[SaveATTV2PrequalResponse]
GO
DROP TYPE [Serviceability].[ATTV2Prequal]
GO


CREATE TYPE [Serviceability].[ATTV2Prequal] AS TABLE(
	[RequestID] [INT] NOT NULL,
	[QuoteLocationProductID] [INT] NOT NULL,
	[ErrorMessage] [VARCHAR](500) NULL,
	[AddressMatchStatus] [VARCHAR](25) NULL,
	[Address] [VARCHAR](150) NULL,
	[houseNumber] [VARCHAR](15) NULL,
	[houseNumberLast] [VARCHAR](15) NULL,
	[streetName] [VARCHAR](150) NULL,
	[StreetThoroughfare] [VARCHAR](15) NULL,
	[unitType] [VARCHAR](25) NULL,
	[unitValue] [VARCHAR](25) NULL,
	[levelType] [VARCHAR](50) NULL,
	[levelValue] [VARCHAR](50) NULL,
	[structureType] [VARCHAR](50) NULL,
	[structureValue] [VARCHAR](50) NULL,
	[City] [VARCHAR](50) NULL,
	[State] [VARCHAR](2) NULL,
	[ZipCode] [VARCHAR](10) NULL,
	[qualTimestamp] [DATETIME] NULL,
	[PrequalStatus] [BIT] NULL,
	[PrequalResults] [VARCHAR](500) NULL,
	[DownloadSpeed] [VARCHAR](50) NULL,
	[UploadSpeed] [VARCHAR](50) NULL,
	[siteName] [VARCHAR](50) NULL,
	[ServiceType] [VARCHAR](25) NULL,
	[GraniteProductFamily] [VARCHAR](100) NULL,
	[GraniteProductType] [VARCHAR](100) NULL,
	[GraniteProductDescription] [VARCHAR](100) NULL,
	[GraniteProductGroup] [VARCHAR](100) NULL,
	[GraniteAccessType] [VARCHAR](100) NULL,
	[GraniteVendor] [VARCHAR](100) NULL,
	[GraniteProductAlias] [VARCHAR](100) NULL,
	[LocationServiceStatus] [VARCHAR](100) NULL
)
GO

CREATE OR ALTER PROCEDURE [Serviceability].[SaveATTV2PrequalResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[ATTV2Prequal] READONLY, 
	@AlternativeAddress		[Serviceability].[AlternatePrequalAddress] READONLY,	
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'ATTV2 API',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  05/12/2021	US#152069   Jbromley		  Quoting Middleware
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

											select DISTINCT
													@InitiatedStatus,
													RequestID,	
													ErrorMessage, 
													getdate()
											from @ResponseDetails


			
					
		INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																				,[Address]																						
																				,[streetName]
																				,[unitType]
																				,[unitValue]
                                                                                ,[elevationType]
																				,[elevationValue]
																				,[structureType]
																				,[structureValue]
																				,Thoroughfare
																				,houseNumber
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
																				,[GraniteProductGroup]
																				,[GraniteAccessType]
																				,[GraniteVendor]
																				,GraniteProductAlias
																				,[Notes]
																				,[CreatedDate]
																				,[PrequalResults]
																				,[PrequalStatus]
																				,[PrequalFailInd]
																				,[InactiveDate]
																				,DownloadSpeed
																				,UploadSpeed
																				,[ApiIndicator]
																				,[LocationServiceStatus])




																		SELECT  [d].[QuoteLocationProductID]
																				,[d].[Address]
																				,[d].[streetName]
																				,[d].[unitType]
																				,[d].[unitValue]
																				,[d].[levelType]
																				,[d].[levelValue]
																				,[d].[structureType]
																				,[d].[structureValue]
																				,[d].[StreetThoroughfare]
																				,[d].[houseNumber]
																				,[d].[City]
																				,[d].[State]
																				,[d].[ZipCode]
																				,'f'--[ReadFlag]
																				,'ATT'
																				,'Broadband'
																				,[d].[ServiceType]
																				,[GraniteProductFamily]
																				,[GraniteProductType]
																				,[GraniteProductDescription]
																				,[GraniteProductGroup]
																				,[GraniteAccessType]
																				,[GraniteVendor]
																				,GraniteProductAlias
																				,case when d.AddressMatchStatus = 'Match' then 'Exact Address' else 'Not Exact Address Match' end
																				,GETDATE()
																				,'MaxDownload:' + d.DownloadSpeed + ' MaxUpload:' + d.UploadSpeed
																				,case when d.PrequalStatus = 0 and d.ErrorMessage <> 'FAILURE' then 'Fail' else 'Pass' end																					
																				,case when d.PrequalStatus = 0 then 1 else 0 end			
																				,case when d.PrequalStatus = 0 then GETDATE() else NULL end			
																				,[Serviceability].[fnGetDecimalSpeed](d.DownloadSpeed)
																				,[Serviceability].[fnGetDecimalSpeed](d.UploadSpeed) 
																				,'ATT'
																				,[LocationServiceStatus]
																		FROM @ResponseDetails d																					
																		where d.GraniteProductAlias IS NOT NULL


		insert into [Serviceability].[PartnerResponseLocationProductLink] (PartnerResponseLocationProductID, PartnerResponseID)
		SELECT  p.PartnerResponseLocationProductID,
				r.PartnerResponseId
		FROM @ResponseDetails d
		JOIN [Serviceability].[PartnerResponse] r on r.PartnerRequestID = d.RequestID						
		JOIN [Serviceability].[PartnerResponseLocationProductDetail] p ON d.QuoteLocationProductID = p.QuoteLocationProductID and p.GraniteVendor = d.GraniteVendor and p.GraniteAccessType = d.GraniteAccessType
		where  NOT EXISTS (select l.PartnerResponseLocationProductID
							FROM [Serviceability].[PartnerResponseLocationProductDetail] s
							join [Serviceability].[PartnerResponseLocationProductLink] l ON s.PartnerResponseLocationProductID = l.[PartnerResponseLocationProductID]
							Where s.QuoteLocationProductID = d.QuoteLocationProductID
							and s.GraniteVendor = d.GraniteVendor and s.GraniteAccessType = d.GraniteAccessType
							and s.GraniteProductGroup = d.GraniteProductGroup and s.GraniteProductAlias = d.GraniteProductAlias)
			
					-- UPDATE p
					--    SET InactiveDate = getdate()
					--    FROM Serviceability.PartnerResponseLocationProductDetail p
					--    join @ResponseDetails rd ON rd.QuoteLocationProductID = p.QuoteLocationProductID
					--    Where p.GraniteAccessType IS NULL and p.GraniteProductType IS NULL
					--    and p.GraniteVendor = rd.GraniteVendor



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
                                                                            'ATT'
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



