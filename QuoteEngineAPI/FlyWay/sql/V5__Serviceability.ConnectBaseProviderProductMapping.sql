USE Quoting
GO

PRINT 'Updating Windstream Ebonded Carrier BIT'

UPDATE Serviceability.ConnectBaseProviderProductMapping
SET EbondedCarrier = 1
WHERE ProviderName = 'Windstream Wholesale'

PRINT 'Windstream Ebonded Carrier BIT updated'

GO