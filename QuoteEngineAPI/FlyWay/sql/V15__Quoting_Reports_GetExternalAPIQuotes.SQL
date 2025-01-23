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
PRINT N'Create OR Altering [Quote].[Reports].[GetExternalAPIQuotes]'
GO
-- Alter procedure IE: create with parameters, headers and example


CREATE OR ALTER   PROCEDURE [Reports].[GetExternalAPIQuotes](  
    @AppCorrelationID       VARCHAR(100) = 'Reports',  
    @ErrInfo                VARCHAR(MAX) = NULL OUTPUT, 
    @ReturnCode             INT   = 0 OUTPUT,
    @StartDate DATETIME,
    @EndDate DATETIME
	 )
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   2.0        01/22/2025                LVardhave        Added Orange CompanyID, Renamed Telefonica
   ---------  ----------    ---------   ---------------  ------------------------------------


select * from quote.quoterequest
order by 1 desc

*********************************************************************************/

BEGIN 
	SET NOCOUNT ON;	
	BEGIN TRY



select      qr.QuoteRequestID,
			qr.QuoteCustomerName,
			qr.CreatedDate,
	
			case when qr.CompanyID LIKE '%COLT%' THEN 'COLT'
				-- WHEN qr.CompanyID LIKE '%G360%' THEN 'G360' COLT, NTT MCN or CustomerNNN 
				 WHEN qr.CompanyID LIKE '%NTT%' THEN 'NTT'
				-- WHEN qr.CompanyID LIKE '%BT%' THEN 'BT'
				 WHEN qr.CompanyID LIKE '%TELEFONICA%' THEN 'Telefonica'
				 WHEN qr.CompanyID LIKE '%ORANGE%' THEN 'Orange'
				 WHEN qr.CompanyID LIKE '%BRITISH-TELECOM%' THEN 'British-Telecom'
				 WHEN qr.CompanyID LIKE '%COMCAST%' THEN 'Comcast'
			END Company,
		
			count(distinct qrl.QuoteRequestLocationID) NumberOfLocations, 
			count(distinct qlp.QuoteRequestLocationProductID) NumberOfDIA,
			STRING_AGG (CONVERT(NVARCHAR(max),qrl.LocationAddress + ' ' + qrl.City + ' ' + qrl.State ), ';') AS [Addresses]
		from Quote.QuoteRequest(nolock) qr
		join Quote.QuoteRequestLocation(nolock) qrl ON qr.QuoteRequestID = qrl.QuoteRequestID
		join Quote.QuoteRequestLocationProduct(nolock) qlp ON qrl.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		Where --qr.CompanyID IS NOT NULL
		   (qr.CompanyID LIKE '%COLT%'  or qr.CompanyID LIKE '%NTT%' or qr.CompanyID LIKE '%TELEFONICA%' or qr.CompanyID LIKE '%ORANGE%' or qr.CompanyID LIKE '%BRITISH-TELECOM%' or qr.CompanyID LIKE '%COMCAST%')
		
		   
								 AND ISNULL(convert(varchar,qr.CreatedDate,101),NULL)between ISNULL(@StartDate, ISNULL(convert(varchar,qr.CreatedDate,101),NULL))
								 AND ISNULL(@EndDate, ISNULL(convert(varchar,qr.CreatedDate,101),NULL))

	    group by qr.CompanyID, qr.QuoteRequestID, qr.QuoteCustomerName,	qr.CreatedDate
		order by qr.CreatedDate desc
	


	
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
