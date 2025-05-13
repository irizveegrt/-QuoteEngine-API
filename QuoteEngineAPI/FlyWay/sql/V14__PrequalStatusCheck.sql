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
PRINT N'Creating [Serviceability].[CheckPrequalStatusVerizon]'
GO


-- Alter procedure IE: create with parameters, headers and example

CREATE OR ALTER FUNCTION [Serviceability].[CheckPrequalStatusVerizon] (
    @QuoteLocationProductID INT,
    @GraniteVendor VARCHAR(100),
	@GraniteProductGroup VARCHAR(100),
	@GraniteProductFamily VARCHAR(100)
)
RETURNS VARCHAR(10)
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   1.0		  5/06/2025      US#141774  James B		     Updating Logic to handle Verizon API based on Granite Product Group   
   2.0		  5/08/2025      US#141774  James B		     Refactoring into Verizon specific function
   ---------  ----------    ---------   ---------------  ------------------------------------
*********************************************************************************/

BEGIN
    DECLARE @Result VARCHAR(10);
    
	-- Check Verizon APIs based on the Granite Product Group
	IF UPPER(@GraniteProductFamily) = 'BROADBAND' AND UPPER(@GraniteVendor) = 'VERIZON' AND UPPER(@GraniteProductGroup) = 'COPPER'
		BEGIN
			IF EXISTS (
				SELECT 1
				FROM Serviceability.PartnerResponseLocationProductDetail
				WHERE QuoteLocationProductID = @QuoteLocationProductID              
						AND ISNULL(UPPER(GraniteVendor),UPPER(PROVIDERNAME)) = UPPER(@GraniteVendor)
						AND UPPER(PrequalStatus) LIKE 'FAIL%'
						AND UPPER(ApiIndicator) IN (
						'NETWORKINTELLIGENCE',
						'BUILDINGSILVER',
						'VERIZON'
						)
			) OR EXISTS (
				SELECT 1
				FROM Serviceability.PartnerResponseLocationProductDetail
				WHERE QuoteLocationProductID = @QuoteLocationProductID              
						AND ISNULL(UPPER(GraniteVendor),UPPER(PROVIDERNAME)) = UPPER(@GraniteVendor)
						AND UPPER(PrequalStatus) LIKE 'PASS%'
						AND UPPER(GraniteProductGroup) = 'FIBER'
						AND UPPER(ApiIndicator) IN (
						'VERIZONV2'
						)
			)
				BEGIN
					SET @Result = 'Fail';  
				END
			ELSE
				BEGIN
					SET @Result = 'Pass';  
				END
		END
	ELSE IF UPPER(@GraniteProductFamily) = 'BROADBAND' AND UPPER(@GraniteVendor) = 'VERIZON' AND UPPER(@GraniteProductGroup) = 'FIBER'
		BEGIN
			IF EXISTS (
				SELECT 1
				FROM Serviceability.PartnerResponseLocationProductDetail
				WHERE QuoteLocationProductID = @QuoteLocationProductID              
						AND ISNULL(UPPER(GraniteVendor),UPPER(PROVIDERNAME)) = UPPER(@GraniteVendor)
						AND UPPER(PrequalStatus) LIKE 'FAIL%'
						AND UPPER(ApiIndicator) IN (
						'NETWORKINTELLIGENCE',
						'BUILDINGSILVER',
						'VERIZONV2'
						)
			)
				BEGIN
					SET @Result = 'Fail';  
				END
			ELSE
				BEGIN
					SET @Result = 'Pass';  
				END
		END
	ELSE
		BEGIN
			SET @Result = 'Fail';  
		END   
 
	RETURN @Result;
END;





GO
IF @@ERROR <> 0 SET NOEXEC ON
GO
PRINT N'Altering [Serviceability].[CheckPrequalStatus]'
GO

-- Alter procedure IE: create with parameters, headers and example

CREATE OR ALTER   FUNCTION [Serviceability].[CheckPrequalStatus] (
    @QuoteLocationProductID INT,
    @GraniteVendor VARCHAR(100),
	@GraniteProductGroup VARCHAR(100),
	@GraniteProductFamily VARCHAR(100),
	@GraniteProductAlias VARCHAR(100)

)
RETURNS VARCHAR(10)
AS
/*******************************************************************************
   Ver        Date          ITPL/Inc    Author           Description
   ---------  ----------    ---------   ---------------  ------------------------------------
   2.0		  1/27/2025                 Loukik V	     Handled Null case for GraniteVendor   
   3.0		  5/08/2025      US#141774  James B		     Refactor Verizon into its own function
   4.0		  5/13/2025      US#152069  James B		     Added ATT Else If Block
   ---------  ----------    ---------   ---------------  ------------------------------------
*********************************************************************************/

BEGIN
    DECLARE @Result VARCHAR(10);

    -- Check Verizon APIs based on the Granite Product Group
	IF UPPER(@GraniteVendor) = 'VERIZON'
		SET @Result = Serviceability.CheckPrequalStatusVerizon(@QuoteLocationProductID, @GraniteVendor, @GraniteProductGroup, @GraniteProductFamily)
	ELSE IF UPPER(@GraniteVendor) = 'ATT'
		IF EXISTS (
			SELECT 1
			FROM Serviceability.PartnerResponseLocationProductDetail
			WHERE QuoteLocationProductID = @QuoteLocationProductID              
				  AND ISNULL(UPPER(GraniteVendor),UPPER(PROVIDERNAME)) = UPPER(@GraniteVendor)
				  AND UPPER(PrequalStatus) LIKE 'PASS%'
				  AND UPPER(GraniteProductAlias) = UPPER(@GraniteProductAlias)
				  AND UPPER(ApiIndicator) = UPPER(@GraniteVendor)
				  AND UPPER(ApiIndicator) NOT IN (
					'NETWORKINTELLIGENCE',
					'BUILDINGSILVER'
				  )
			)
			BEGIN
				SET @Result = 'Pass';  
			END
		ELSE
			BEGIN
				SET @Result = 'Fail';  
			END    

	ELSE -- General Vendor Check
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
