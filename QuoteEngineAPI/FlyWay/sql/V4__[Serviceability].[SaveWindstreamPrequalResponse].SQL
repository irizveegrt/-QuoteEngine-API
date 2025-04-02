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
PRINT N'Create OR Altering Save Windstream SPROC'
GO

/****** Object:  StoredProcedure [Serviceability].[SaveWindstreamPrequalResponse]    Script Date: 4/2/2025 3:41:07 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [Serviceability].[SaveWindstreamPrequalResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[WindstreamPrequal] READONLY, 
--	@PartnerResponseID		INT = NULL OUTPUT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Windstream API',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  12/22/2021	 130860      Ilya			  Quoting Middleware
   2.0		  04/02/2025	             Jbromley		  Fixing App ID and naming Windstream convention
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
													   Message, 
														getdate()
												from @ResponseDetails

					--	SET @PartnerResponseID = SCOPE_IDENTITY()


		   
					update p
					set 
						p.Address = rd.Address,
						p.City = rd.City,
						p.State = rd.State,
						p.Zip = rd.ZipCode,
						p.[streetName] = rd.[streetName],
						p.[streetPrefix] = rd.[streetPrefix],
						p.[streetSuffix] = rd.[streetSuffix],
						p.[Thoroughfare] = rd.streeType,
				    	p.PrequalFailInd = case when rd.PrequalStatus in ('Failed','Fail') then 1 else p.PrequalFailInd end,
						p.PrequalResults = 'MaxDownload:' + rd.maximumDownloadSpeed + ' MaxUpload:' + rd.maximumUploadSpeed,
						p.PrequalStatus = case when rd.PrequalStatus = 'Passed' then 'Pass'
											   when rd.PrequalStatus = 'Failed' then 'Fail'
											else rd.PrequalStatus end,
						p.DownloadSpeed = [Serviceability].[fnGetDecimalSpeed](rd.maximumDownloadSpeed),
						p.UploadSpeed = [Serviceability].[fnGetDecimalSpeed](rd.maximumUploadSpeed),
						p.ProductSubType = rd.PriceTier,
						p.ApiIndicator = 'Windstream'
					from [Serviceability].[PartnerResponseLocationProductDetail] p
					join Quote.QuoteRequestLocationProduct lp ON p.QuoteLocationProductID = lp.QuoteRequestLocationProductId
					join @ResponseDetails rd ON lp.QuoteRequestLocationProductId = rd.QuoteLocationProductID 
					and p.GraniteVendor = rd.GraniteVendor and p.GraniteProductGroup = rd.GraniteProductGroup and p.GraniteAccessType = rd.GraniteAccessType
					   

		   INSERT INTO [Serviceability].[PartnerResponseLocationProductLink] ([PartnerResponseLocationProductID], [PartnerResponseId])
		   SELECT   pr.PartnerResponseLocationProductID,
					rp.PartnerResponseId
		   FROM [Serviceability].[PartnerResponseLocationProductDetail] pr
		   JOIN @ResponseDetails rd ON pr.QuoteLocationProductID  = rd.QuoteLocationProductID
		   join [Serviceability].[PartnerResponse] rp ON rd.RequestID = rp.PartnerRequestID
		   and pr.GraniteVendor = rd.GraniteVendor and pr.GraniteProductGroup = rd.GraniteProductGroup and pr.GraniteAccessType = rd.GraniteAccessType

				    INSERT INTO [Serviceability].[PartnerResponseLocationProductDetail] (  QuoteLocationProductID																				
																						  ,[houseNumber]
																						  ,[Address]
																						  ,streetPrefix
																						  ,[streetName]
																						  ,[streetSuffix]
																						  ,[Thoroughfare]																						
																						  ,[City]
																						  ,[State]
																						  ,[Zip]
																						  ,[ReadFlag]
																						  ,[ProviderName]
																						  ,[ProductName]																						
																						  ,[ProductType]		
																						  ,ProductSubType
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
																						  ,DownloadSpeed
																						  ,UploadSpeed
																						  ,ApiIndicator)




																					SELECT  QuoteLocationProductId
																						  ,[streetNumber]
																						  ,[Address]	
																						  ,streetPrefix
																						  ,[streetName]
																						  ,[streetSuffix]																					  
																						  ,[streeType]																						 
																						  ,[City]
																						  ,[State]
																						  ,[ZipCode]
																						  ,'f'--[ReadFlag]	
																						  ,'Windstream'
																						  ,d.PriceDescription																																											 
																						  ,d.Chipset
																						  ,d.PriceTier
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
																						  ,d.PriceDescription
																						  ,GETDATE()
																						  ,'MaxDownload:' + d.maximumDownloadSpeed + ' MaxUpload:' + d.maximumUploadSpeed
																						  ,case when d.PrequalStatus = 'Passed' then 'Pass'
																							    when d.PrequalStatus = 'Failed' then 'Fail'
																							else d.PrequalStatus end	
																					      ,[Serviceability].[fnGetDecimalSpeed](d.maximumDownloadSpeed)
																						  ,[Serviceability].[fnGetDecimalSpeed](d.maximumUploadSpeed) 
																						  ,'Windstream'
																					FROM @ResponseDetails d																					
																					where NOT EXISTS (SELECT QuoteLocationProductID, GraniteVendor, GraniteAccessType
																									FROM [Serviceability].[PartnerResponseLocationProductDetail] s
																									Where s.QuoteLocationProductID = d.QuoteLocationProductID
																									and s.GraniteVendor = d.GraniteVendor and s.GraniteAccessType = d.GraniteAccessType)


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
																	   and s.GraniteVendor = d.GraniteVendor and s.GraniteAccessType = d.GraniteAccessType)
			

						UPDATE p
					   SET InactiveDate = getdate()
					   FROM Serviceability.PartnerResponseLocationProductDetail p
					   join @ResponseDetails rd ON rd.QuoteLocationProductID = p.QuoteLocationProductID
					   Where p.GraniteAccessType IS NULL and p.GraniteProductType IS NULL
					   and p.GraniteVendor = rd.GraniteVendor
	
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
