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
-- New/Adding Granite Rural Broadband Providers --


INSERT INTO Serviceability.ConnectBaseProviderProductMapping
(
    ProviderName,
    ProductName,
    ProductTech,
    GraniteProvider,
    GraniteProductGroup,
    GraniteAccessType,
    Notes,
    CreatedBy,
    CreatedDate,
    UpdatedDate,
    InactiveDate,
    CustomProducts,
    UpdatedBy,
    EbondedCarrier
)
VALUES
('123Net', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Adams Telephone Co-Operative', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('ALBANY FIBER COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('ARISTATA COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Arriva', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Boldyn Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Cal.Net', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('CENTRAL BROADBAND', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Citizens Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('EARTHLINK LLC', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('FARMERS COOPERATIVE TELEPHONE COMPANY', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Fiberspring', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Firstdigital', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('HAVILAND BROADBAND', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Liberty Communications Usvi', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Nextlink Internet', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Nova', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('PLATEAU', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Proximity Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Quantcom', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Rally Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('RC Technologies', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Swoop', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('The Computer Works', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('TREMOLO COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Usa Communications Coop', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Vast Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Vexus Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('West Wisconsin Telcom', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('ZENTRO', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Anthem Broadband', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Astrea', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Avatel', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Beanfield Metroconnect', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('BRETTON WOODS TELEPHONE COMPANY', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('CENTRACOM', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Clearwave Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('CloudTelephone.Net', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('DFT COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('DigiWeb', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Direct Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Dobson Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('GIANT COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Gonetspeed', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Hamilton Telecommunications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Hancock Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Highline', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('JBN TELEPHONE COMPANY', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('JT GROUP', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Kanokla Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Kaptel', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Kctc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('KMTELECOM', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Kudzu Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('LIGTEL COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('LINCOLNVILLE TELEPHONE COMPANY', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Liquid Intelligent Technologies', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Lumos Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('M2 nGage', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('M2X Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Magnet Plus', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Matanuska Telecom Association Inc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Mercury Broadband', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('MICHIGAN BROADBAND SERVICES', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('MTA Solutions', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('MTCC', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Nextcity Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('NIKOLA BROADBAND', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Northland Communications - NY', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Norvado Inc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('NTT Ltd', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Nuvera', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Omni Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Ozark Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Panora Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Pelican Broadband', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Point Broadband Llc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('PROVALUE NET', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('PSC FIBER', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Rango Broadband', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('REV', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Riviera Telephone Company Inc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('RTC Networks', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Rural Telecom Inc', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('San Bruno Citynet Services', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Sangoma', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Sctelcom', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('SDN COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Silver Star Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('SKYWIRE NETWORKS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('South Slope Cooperative Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('SpeedCast', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Tialis Limited', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Twin Valley Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('United Electric Cooperative', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('V1 FIBER', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Verve', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('VPS Network Alliance', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Wilkes Communications', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('WNM COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Wvt Fiber', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Xtream Services', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Zentro', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Zirrus', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('PUBLIC SERVICE COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, 'To Finish', 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('USA COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, 'To Finish', 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('Fastwyre Broadband', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0),
('TRI-COUNTY COMMUNICATIONS', NULL, NULL, 'GRANITE RURAL BROADBAND', NULL, NULL, NULL, 28537, GETDATE(), NULL, NULL, NULL, NULL, 0)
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
JOIN Serviceability.ProductCombinations pc ON (
	UPPER(pc.GraniteProductGroup) = 'COAX' AND UPPER(pc.GraniteAccessType) = 'CABLE'
	OR UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP'
)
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
    AND (EbondedCarrier IS NULL OR EbondedCarrier = 0)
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

---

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
    AND (EbondedCarrier IS NULL OR EbondedCarrier = 0)
	AND UPPER(GraniteProvider) = 'SHENTEL'
	AND UPPER(ProviderName) = 'SHENTEL'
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
JOIN Serviceability.ProductCombinations pc ON UPPER(pc.GraniteProductGroup) = 'FIBER' AND UPPER(pc.GraniteAccessType) = 'DRY LOOP'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'BLACKFOOT COMMUNICATIONS' WHERE UPPER(ProviderName) = 'BLACKFOOT'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'C Spire' WHERE UPPER(ProviderName) = 'TROY CABLE'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'CABLELYNX BROADBAND' WHERE UPPER(ProviderName) = 'CAM-TEL'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'COGECO' WHERE UPPER(ProviderName) = 'DERYTELECOM'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Fastwyre' WHERE UPPER(ProviderName) = 'AMERICAN BROADBAND'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Focus Broadband' WHERE UPPER(ProviderName) = 'ATLANTIC TELEPHONE MEMBERSHIP CORP'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'WESTERN IOWA NETWORKS' WHERE UPPER(ProviderName) = 'BREDA TELEPHONE CORP'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Wired Or Wireless' WHERE UPPER(ProviderName) = 'AIR-PIPE'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Bluepeak' WHERE UPPER(ProviderName) = 'VAST BROADBAND'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'GREATWAVE COMMUNICATIONS' WHERE UPPER(ProviderName) = 'THE CONNEAUT TELEPHONE COMPANY'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'LIGHTCURVE' WHERE UPPER(ProviderName) = 'RAINIER CONNECT'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'MTC CABLE' WHERE UPPER(ProviderName) = 'MARGARETVILLE TELEPHONE COMPANY'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'NEFCOM COMMUNICATIONS' WHERE UPPER(ProviderName) = 'NEFCOM'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'PINPOINT FIBER' WHERE UPPER(ProviderName) = 'PINPOINT'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Route 66 Broadband' WHERE UPPER(ProviderName) = 'GOLDEN VALLEY CABLE & COMMUNICATIONS INC'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'SC Broadband' WHERE UPPER(ProviderName) = 'SOUTH CENTRAL COMMUNICATIONS'
;

UPDATE Serviceability.ConnectBaseProviderProductMapping SET ProviderName = 'Varcomm' WHERE UPPER(ProviderName) = 'ROOME TELECOMMUNICATIONS INC'
;

