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
PRINT N'Create OR Altering FUNCTION [Quote].[Serviceability].[CheckPrequalStatus]'
GO
-- Alter procedure IE: create with parameters, headers and example
USE [Quoting]
GO
/****** Object:  UserDefinedFunction [Serviceability].[CheckPrequalStatus]    Script Date: 1/26/2025 11:27:34 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
-- Alter procedure IE: create with parameters, headers and example

ALTER   FUNCTION [Serviceability].[CheckPrequalStatus] (
    @QuoteLocationProductID INT,
    @GraniteVendor VARCHAR(100)
)
RETURNS VARCHAR(10)
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   2.0		  1/27/2025                 Loukik V	     Handled Null case for GraniteVendor   
   ---------  ----------    ---------   ---------------  ------------------------------------
*********************************************************************************/

BEGIN
    DECLARE @Result VARCHAR(10);
    
    -- Check if there are any records where PrequalStatus = 'Fail'
    IF EXISTS (
        SELECT 1
        FROM Serviceability.PartnerResponseLocationProductDetail
        WHERE QuoteLocationProductID = @QuoteLocationProductID              
			  AND ISNULL(UPPER(GraniteVendor),UPPER(PROVIDERNAME)) = UPPER(@GraniteVendor)
              AND UPPER(PrequalStatus) LIKE 'FAIL%'
			  )
    BEGIN
        SET @Result = 'Fail';  
    END
    ELSE
    BEGIN
        SET @Result = 'Pass';  
    END    
 
    RETURN @Result;
END;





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
