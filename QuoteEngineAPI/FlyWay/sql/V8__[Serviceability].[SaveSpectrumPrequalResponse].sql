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
PRINT N'Updating [Serviceability].[SaveSpectrumPrequalResponse]'
GO






CREATE OR ALTER PROCEDURE [Serviceability].[SaveSpectrumPrequalResponse]( 
	@SessionID              BIGINT = 0, 
	@ResponseDetails		[Serviceability].[SpectrumPrequal] READONLY, 
--	@PartnerResponseID		INT = NULL OUTPUT, 
	@MachineName            VARCHAR(100) = NULL,  
    @AppCorrelationID       VARCHAR(100) = 'Spectrum API',  
    @ApplicationName        VARCHAR(100) = NULL,
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT  )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  12/22/2021	 130860      Ilya			  Quoting Middleware
   2.0		  04/04/2025			     JBromley		  Adding Symmetrical or not from Spectrum API (Fiber Status into Granite Product Detail 3)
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
															PartnerStatusCode,
															CreatedDate)

												select DISTINCT
													   @InitiatedStatus,
													   RequestID,	
													   ResponseMessage, 
													   ResponseCode ,
														getdate()
												from @ResponseDetails

					--	SET @PartnerResponseID = SCOPE_IDENTITY()

		   INSERT INTO [Serviceability].[PartnerResponseLocationProductLink] ([PartnerResponseLocationProductID], [PartnerResponseId])
		   SELECT   pr.PartnerResponseLocationProductID,
					rp.PartnerResponseId
		   FROM [Serviceability].[PartnerResponseLocationProductDetail] pr
		   JOIN @ResponseDetails rd ON pr.QuoteLocationProductID  = rd.QuoteLocationProductID
		   join [Serviceability].[PartnerResponse] rp ON rd.RequestID = rp.PartnerRequestID
		   and pr.ProviderName like '%Spectrum%' 

			
			update pr
			set pr.PrequalResults = rd.PrequalResults,
				pr.PrequalStatus = case when rd.PrequalMappedStatus = 'Passed' then 'Pass' 
								        when rd.PrequalMappedStatus = 'Failed' then 'Fail'
								   else rd.PrequalMappedStatus end ,
				pr.PrequalFailInd = case when rd.PrequalMappedStatus in ('Fail','Failed') then 1 else 0 end,
				pr.Address = rd.Address1,
				pr.City = rd.City,
				pr.State = rd.State,
				pr.Zip = rd.ZipCode,
				pr.ApiIndicator ='Spectrum',
				pr.GraniteProductDetail3 = rd.FiberStatus
				--pr.ReadFlag = 'f'
				--GraniteProductFamily = rd.GraniteProductFamily,
				--GraniteAccessType = rd.GraniteAccessType,
				--GraniteProductDescription = rd.GraniteProductDescription,
				--GraniteProductDetail1 = rd.GraniteProductDetail1,
				--GraniteProductDetail2 = rd.GraniteProductDetail2,
				--GraniteSpeed = rd.GraniteSpeed,
				--GraniteSpeedUnit = rd.GraniteSpeedUnit,
				--GraniteVendor = rd.GraniteVendor
			from  [Serviceability].[PartnerResponseLocationProductDetail] pr
			JOIN @ResponseDetails rd ON pr.QuoteLocationProductID  = rd.QuoteLocationProductID
			and pr.ProviderName like '%Spectrum%' 


	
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
