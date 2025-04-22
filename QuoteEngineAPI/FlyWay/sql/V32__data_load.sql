USE Quoting
GO

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Product Combinations --

INSERT INTO Serviceability.ProductCombinations
(
    ProductCombinationID,
    GraniteProductGroup,
    GraniteAccessType,
    ConnectBaseProductName,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)
VALUES
(   1,      -- ProductCombinationID - int
    'COAX',     -- GraniteProductGroup - varchar(100)
    'CABLE',     -- GraniteAccessType - varchar(100)
    'Coax/HFC', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
),
(   2,      -- ProductCombinationID - int
    'COPPER',     -- GraniteProductGroup - varchar(100)
    'DRY LOOP',     -- GraniteAccessType - varchar(100)
    'Copper', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
),
(   3,      -- ProductCombinationID - int
    'COPPER',     -- GraniteProductGroup - varchar(100)
    'LINE SHARE',     -- GraniteAccessType - varchar(100)
    'Copper', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
),
(   4,      -- ProductCombinationID - int
    'FIBER',     -- GraniteProductGroup - varchar(100)
    'DRY LOOP',     -- GraniteAccessType - varchar(100)
    'Fiber', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
),
(   5,      -- ProductCombinationID - int
    'LAYER 3',     -- GraniteProductGroup - varchar(100)
    'GE TAIL',     -- GraniteAccessType - varchar(100)
    'Fiber', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
)
,
(   6,      -- ProductCombinationID - int
    'LAYER 3',     -- GraniteProductGroup - varchar(100)
    'FE TAIL',     -- GraniteAccessType - varchar(100)
    'Fiber', -- ConnectBaseProductName - varchar(100)
    GETDATE(),
    28537,
    NULL,
    NULL,
    NULL
)
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Granite Rural Broadband Providers --

WITH GraniteRuralBB AS (
    SELECT 
        ProviderMappingID,
        ProviderName,
        GraniteProvider,
        ProductName,
        ProductTech,
        EbondedCarrier,
        CustomProducts,
        InactiveDate
    FROM Serviceability.ConnectBaseProviderProductMapping
    WHERE UPPER(GraniteProvider) = 'GRANITE RURAL BROADBAND'
)
INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)
SELECT GraniteRuralBB.ProviderMappingID,
    pc.ProductCombinationID,
    0,
    GraniteRuralBB.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    GraniteRuralBB.InactiveDate
FROM GraniteRuralBB
JOIN Serviceability.ProductCombinations pc ON UPPER(pc.GraniteProductGroup) = 'COAX' AND UPPER(pc.GraniteAccessType) = 'CABLE';
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Normal Providers --

WITH NormalProviders AS (
    SELECT 
        ProviderMappingID,
        ProviderName,
        GraniteProvider,
        ProductName,
        EbondedCarrier,
        CustomProducts,
        GraniteProductGroup,
        GraniteAccessType,
        InactiveDate
    FROM Serviceability.ConnectBaseProviderProductMapping
    WHERE UPPER(GraniteProvider) <> 'GRANITE RURAL BROADBAND'
    AND EbondedCarrier IS NULL
    AND ProductName IS NOT NULL
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)
SELECT NormalProviders.ProviderMappingID, 
    pc.ProductCombinationID, 
    0, 
    NormalProviders.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    NormalProviders.InactiveDate
FROM NormalProviders
JOIN Serviceability.ProductCombinations pc ON UPPER(pc.ConnectBaseProductName) = UPPER(NormalProviders.ProductName)
	AND UPPER(pc.GraniteProductGroup) = UPPER(NormalProviders.GraniteProductGroup)
	AND UPPER(pc.GraniteAccessType) = UPPER(NormalProviders.GraniteAccessType)
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- ATT --

WITH ATT AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider)= 'ATT'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT ATT.ProviderMappingID,
	pc.ProductCombinationID,
	ATT.EbondedCarrier,
	ATT.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    ATT.InactiveDate
FROM ATT
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Brightspeed --

WITH Brightspeed AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) = 'BRIGHTSPEED'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Brightspeed.ProviderMappingID,
	pc.ProductCombinationID,
	Brightspeed.EbondedCarrier,
	Brightspeed.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Brightspeed.InactiveDate
FROM Brightspeed
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Comcast --

WITH Comcast AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider)= 'COMCAST'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Comcast.ProviderMappingID,
	pc.ProductCombinationID,
	Comcast.EbondedCarrier,
	Comcast.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Comcast.InactiveDate
FROM Comcast
JOIN Serviceability.ProductCombinations pc ON UPPER(pc.GraniteProductGroup) = 'COAX' AND UPPER(pc.GraniteAccessType) = 'CABLE'
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- CenturyLink/Lumen --

WITH CenturyLink AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) LIKE '%CENTURYLINK%'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT CenturyLink.ProviderMappingID,
	pc.ProductCombinationID,
	CenturyLink.EbondedCarrier,
	CenturyLink.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    CenturyLink.InactiveDate
FROM CenturyLink
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'LINE SHARE')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Frontier --

WITH Frontier AS(
	SELECT TOP 1
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) LIKE '%FRONTIER%'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Frontier.ProviderMappingID,
	pc.ProductCombinationID,
	CASE WHEN UPPER(pc.GraniteProductGroup) = 'COPPER' THEN 1 ELSE 0 END EbondedCarrier,
	Frontier.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Frontier.InactiveDate
FROM Frontier
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'LINE SHARE')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Spectrum --

WITH Spectrum AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) LIKE '%SPECTRUM%'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Spectrum.ProviderMappingID,
	pc.ProductCombinationID,
	Spectrum.EbondedCarrier,
	Spectrum.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Spectrum.InactiveDate
FROM Spectrum
JOIN Serviceability.ProductCombinations pc ON 
	UPPER(pc.GraniteProductGroup) = 'COAX' 
	AND UPPER(pc.GraniteAccessType) = 'CABLE'
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Verizon --

WITH Verizon AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) = 'VERIZON'
	AND UPPER(cb_old.CustomProducts) = 'VERIZON FTTI'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Verizon.ProviderMappingID,
	pc.ProductCombinationID,
	Verizon.EbondedCarrier,
	CASE WHEN UPPER(pc.GraniteProductGroup) = 'FIBER' THEN Verizon.CustomProducts ELSE NULL END CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Verizon.InactiveDate
FROM Verizon
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'LINE SHARE')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;

------------------------------------------------------------------------------------------------------------------------------------------------------
-- Windstream --

WITH Windstream AS(
	SELECT 
		cb_old.ProviderMappingID,
		1 AS [EbondedCarrier],
		cb_old.CustomProducts,
		cb_old.GraniteProductGroup,
		cb_old.GraniteAccessType,
        cb_old.InactiveDate
	FROM Serviceability.ConnectBaseProviderProductMapping cb_old
	WHERE cb_old.EbondedCarrier = 1
	AND UPPER(cb_old.GraniteProvider) LIKE '%WINDSTREAM%'
)

INSERT INTO Serviceability.ConnectBaseProductCombinationMapping
(
    ProviderMappingID,
    ProductCombinationID,
    EbondedCarrier,
    CustomProducts,
    CreatedDate,
    CreatedBy,
    UpdatedDate,
    UpdatedBy,
    InactiveDate
)

SELECT Windstream.ProviderMappingID,
	pc.ProductCombinationID,
	Windstream.EbondedCarrier,
	Windstream.CustomProducts,
    GETDATE(),
    28537,
    NULL,
    NULL,
    Windstream.InactiveDate
FROM Windstream
JOIN Serviceability.ProductCombinations pc ON 
(UPPER(pc.GraniteProductGroup) = 'COPPER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
OR
(UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP')
;