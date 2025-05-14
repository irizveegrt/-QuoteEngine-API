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
CREATE TYPE [Serviceability].[ATTV2Prequal] AS TABLE
(
[RequestID] [int] NOT NULL,
[QuoteLocationProductID] [int] NOT NULL,
[ErrorMessage] [varchar] (500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[AddressMatchStatus] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[Address] [varchar] (150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[houseNumber] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[houseNumberLast] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[streetName] [varchar] (150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[StreetThoroughfare] [varchar] (15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[unitType] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[unitValue] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[levelType] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[levelValue] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[structureType] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[structureValue] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[City] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[State] [varchar] (2) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[ZipCode] [varchar] (10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[qualTimestamp] [datetime] NULL,
[PrequalStatus] [bit] NULL,
[PrequalResults] [varchar] (500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[DownloadSpeed] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[UploadSpeed] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[siteName] [varchar] (50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[ServiceType] [varchar] (25) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductFamily] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductType] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductDescription] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductGroup] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteAccessType] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteVendor] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[GraniteProductAlias] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[LocationServiceStatus] [varchar] (100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL
)
GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Creating [Serviceability].[SaveATTV2PrequalResponse]'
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
																				,[rangeStartNumber]
																				,[rangeEndNumber]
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
																				,CASE WHEN [d].[houseNumberLast] IS NOT NULL AND [d].[houseNumberLast] <> '' THEN [d].[houseNumber] ELSE NULL END
																				,CASE WHEN [d].[houseNumberLast] IS NOT NULL AND [d].[houseNumberLast] <> '' THEN [d].[houseNumberLast] ELSE NULL END
																				,[d].[StreetThoroughfare]
																				,[d].[houseNumber]
																				,[d].[City]
																				,[d].[State]
																				,[d].[ZipCode]
																				,'f'--[ReadFlag]
																				,'ATT'
																				,'Broadband'
																				,[d].[ServiceType]
																				,[d].[GraniteProductFamily]
																				,[d].[GraniteProductType]
																				,[d].[GraniteProductDescription]
																				,[d].[GraniteProductGroup]
																				,[d].[GraniteAccessType]
																				,[d].[GraniteVendor]
																				,[d].[GraniteProductAlias]
																				,case when [d].[AddressMatchStatus] = 'Match' then 'Exact Address' else 'Not Exact Address Match' end
																				,GETDATE()
																				,'MaxDownload:' + [d].[DownloadSpeed] + ' MaxUpload:' + [d].[UploadSpeed]
																				,case when [d].[PrequalStatus] = 0 then 'Fail' else 'Pass' end																					
																				,case when [d].[PrequalStatus] = 0 then 1 else 0 end			
																				,case when [d].[PrequalStatus] = 0 then GETDATE() else NULL end			
																				,[Serviceability].[fnGetDecimalSpeed]([d].[DownloadSpeed])
																				,[Serviceability].[fnGetDecimalSpeed]([d].[UploadSpeed]) 
																				,'ATT'
																				,[d].[LocationServiceStatus]
																		FROM @ResponseDetails d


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
