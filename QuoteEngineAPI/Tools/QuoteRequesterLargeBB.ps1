#$total=10
#for($i=0 ; $i -le $total; $i++){
#  Invoke-WebRequest -Method POST `
#                -Body "{'CustomerID':'105119878','TransmissionReference':'96','Format':'JSON','Actions':'Check','Records':[{'RecordID':'312','AddressLine1':'100NewportAvenueExt','AddressLine2':'','City':'Quincy','State':'MA','PostalCode':'01271'},{'RecordID':'313','AddressLine1':'150NewportAvenueExt','AddressLine2':'','City':'Quincy','State':'MA','PostalCode':'01271'}]}" `
#                -Uri "https://qsit.granitenet.com/qeapi/quote" `
#                -ContentType "application/json" `
#                -UseBasicParsing | Out-Null
#  $percent = [math]::truncate($i/$total*100)
#  Write-Progress -Activity "Reqs Progress" -Status "$i out of $total requests completed. $percent% Complete:" -PercentComplete $percent;
#} 


workflow asloadtest{
	Param($NumberofConnections)

	$array = 1..$NumberofConnections
 
	function ASLoadTest($i){

                Invoke-WebRequest -Method POST `
                -Body '{
  "quoteRequestID": "456456",
  "quoteRequestStatus": "LA",
  "CustomerName": "Pete Test Opportunity",
  "ContactName": "A3Test",
  "Email": "test@a3.com",
  "phone": "647-647-7000",
  "quoteLocationProducts": [
    {
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    },
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    }
,
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    }
,
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    }
,
{
      "quoteLocationID": "a8y8B0000000K1wQAE",
      "quoteLocationName": "East corridor",
      "quoteTelephone": "3186366378",
      "quoteAddress1": "6310 Jefferson Paige Rd",
      "quoteAddress2": "null null",
      "quoteCity": "SHREVEPORT",
      "quoteState": "LA",
      "quoteZipCode": "71119",
      "quoteGLCode": "789-4561-719",
      "quoteLocationStoreNumber": "4",
      "graniteQuoteLocationProducts": [
        {
          "graniteQuoteLocationProductID": "a8s8B0000008rBeQAI",
          "productFamily": "Broadband",
          "productType": "Broadband",
          "accessType": "CABLE",
          "accessType2": "FIBER",
          "minSpeed": "1.5M/384K",
          "ipType": "STATIC",
          "ipBlock": "16 IP Addresses",
          "term": "3 Years",
          "RouterInfo": null
        }
      ]
    }

  ]
}
' `
                -Uri "https://localhost:6001/qeapi/Quote" `
                -ContentType "application/json" `
                -UseBasicParsing | Out-Null
  #$percent = [math]::truncate($i/$total*100)
  #Write-Progress -Activity "Reqs Progress" -Status "$i out of $total requests completed. $percent% Complete:" -PercentComplete $percent;
	}

	foreach -parallel ($i in $array)
	{
		ASLoadTest $i
	}	

}
 
cls
asloadtest 1