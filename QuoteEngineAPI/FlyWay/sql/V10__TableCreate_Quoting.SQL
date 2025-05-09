-- US # 132915 - Windstream, Lumen API Caching

USE [Quoting]
GO

----------------------------------------------------------------

-- Step1 :
-- Create Schema

IF NOT EXISTS (SELECT schema_name FROM information_schema.schemata WHERE schema_name = 'Cache')
   BEGIN
       EXEC('CREATE SCHEMA Cache');
	   PRINT 'Step 1 - Complete.'
   END
GO

----------------------------------------------------------------

-- Step 2 :
-- Create Table for Caching - Windstream

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES  WHERE TABLE_NAME  = 'WindstreamApiCache' AND TABLE_SCHEMA = ('Cache'))
	BEGIN  
			CREATE TABLE [Cache].[WindstreamApiCache] (
			[CacheId] [int] not null identity(1,1),   
			[StandardizationResponseId] [int] NOT NULL,
			[QuoteRequestLocationProductID] [int] NOT NULL,			
			[Address1] [varchar](100) NULL,
			[Address2] [varchar](50) NULL,
			[City] [varchar](30) NULL,
			[State] [varchar](2) NULL,
			[ZipCode] [varchar](15) NULL,
			[Country] [varchar](100) NULL,	
			[HouseNumber] [varchar](50) NULL,
			[StreetName] [varchar](100) NULL,
			[StreetSuffix] [varchar](50) NULL,
			[SuiteName] [varchar](50) NULL,
			[SuiteNumber] [varchar](50) NULL,
			[PreDirection] [varchar](50) NULL,
			[PostDirection] [varchar](50) NULL,
			[Suite] [varchar](50) NULL,
			[AddressExtras] [varchar](50) NULL,
			[CountryName] [varchar](75) NULL,		
			[ApiRequest] [nvarchar](max) NULL,
			[ApiResponse] [nvarchar](max) NULL,			
			[CreateDate] DATETIME DEFAULT GETDATE() NOT NULL,
			[InActive]  DATETIME NULL
		    )
			
		CREATE INDEX idx_full_address_query
		ON [Cache].[WindstreamApiCache] (Address1, Address2, StreetName, City, State, ZipCode, Country)
		
		PRINT 'Step 2 - Complete.'
 END
GO

----------------------------------------------------------------

-- Step 3 :
-- Create Table for Caching - Lumen

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES  WHERE TABLE_NAME  = 'LumenApiCache' AND TABLE_SCHEMA = ('Cache'))
	BEGIN  
			CREATE TABLE [Cache].[LumenApiCache] (
			[CacheId] [int] not null identity(1,1),   
			[StandardizationResponseId] [int] NOT NULL,
			[QuoteRequestLocationProductID] [int] NOT NULL,			
			[Address1] [varchar](100) NULL,
			[Address2] [varchar](50) NULL,
			[City] [varchar](30) NULL,
			[State] [varchar](2) NULL,
			[ZipCode] [varchar](15) NULL,
			[Country] [varchar](100) NULL,	
			[HouseNumber] [varchar](50) NULL,
			[StreetName] [varchar](100) NULL,
			[StreetSuffix] [varchar](50) NULL,
			[SuiteName] [varchar](50) NULL,
			[SuiteNumber] [varchar](50) NULL,
			[PreDirection] [varchar](50) NULL,
			[PostDirection] [varchar](50) NULL,
			[Suite] [varchar](50) NULL,
			[AddressExtras] [varchar](50) NULL,
			[CountryName] [varchar](75) NULL,		
			[ApiRequest] [nvarchar](max) NULL,
			[ApiResponse] [nvarchar](max) NULL,			
			[CreateDate] DATETIME DEFAULT GETDATE() NOT NULL,
			[InActive]  DATETIME NULL
		    )
			
		CREATE INDEX idx_full_address_query
		ON [Cache].[LumenApiCache] (Address1, Address2, StreetName, City, State, ZipCode, Country)
		
		PRINT 'Step 3 - Complete.'
 END
GO

