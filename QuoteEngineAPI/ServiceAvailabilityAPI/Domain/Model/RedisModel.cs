using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using EventBus.Messages.Events;
using static DomainQE.Models.Shared;

namespace Domain.Model
{
    /// <summary>
    /// Redis Model class for interacting with the Redis Carrier Cache
    /// </summary>
    public class RedisModel
    {
        /// <summary>
        /// Constructor, namely to set the current database to no carrier.
        /// </summary>
        public RedisModel()
        {
            currentDatabase = RedisEnums.Databases.NoCarrier;
        }

        /// <summary>
        /// The current Database represented as an Enum
        /// </summary>
        public RedisEnums.Databases currentDatabase { get; set; }

        /// <summary>
        /// Set the current Redis Database based on the API
        /// </summary>
        /// <param name="inputAPI"></param>
        public void setCurrentDatabase(string inputAPI)
        {
            switch (inputAPI)
            {
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.ATT.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.ATT;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.ATTV2.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.ATTV2;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.BRIGHTSPEED.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.BRIGHTSPEED;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.COMCAST.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.COMCAST;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.FRONTIER.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.FRONTIER;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.LUMEN.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.LUMEN;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.SPECTRUM.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.SPECTRUM;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.VERIZON.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.VERIZON;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.VERIZONV2.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.VERIZONV2;
                    break;
                case string API
                    when StringHelper.CompareString(
                        API,
                        RedisEnums.Databases.WINDSTREAM.ToString(),
                        StringHelper.ComparisonType.Equals
                    ):
                    currentDatabase = RedisEnums.Databases.WINDSTREAM;
                    break;
                default:
                    currentDatabase = RedisEnums.Databases.NoCarrier;
                    break;
            }
        }

        /// <summary>
        /// Generates a Hash Key based on address fields
        /// </summary>
        /// <param name="carrierDatabaseCacheRecord">The Carrier Cache record with address fields</param>
        /// <returns>String hash of the address</returns>
        public string GetAddressHaskKey(CarrierDatabaseCacheRecord carrierDatabaseCacheRecord)
        {
            string result = string.Empty;

            if (carrierDatabaseCacheRecord != null)
            {
                SHA256 mySha = SHA256.Create();
                var standAddrHashString =
                    carrierDatabaseCacheRecord.Address1
                    + carrierDatabaseCacheRecord.Address2
                    + carrierDatabaseCacheRecord.City
                    + carrierDatabaseCacheRecord.State
                    + carrierDatabaseCacheRecord.ZipCode
                    + carrierDatabaseCacheRecord.Country
                    + carrierDatabaseCacheRecord.CountryName
                    + carrierDatabaseCacheRecord.HouseNumber
                    + carrierDatabaseCacheRecord.StreetName
                    + carrierDatabaseCacheRecord.StreetSuffix
                    + carrierDatabaseCacheRecord.SuiteName
                    + carrierDatabaseCacheRecord.SuiteNumber
                    + carrierDatabaseCacheRecord.PreDirection
                    + carrierDatabaseCacheRecord.PostDirection
                    + carrierDatabaseCacheRecord.AddressExtras;
                var standAddrTestHash = mySha.ComputeHash(
                    Encoding.UTF8.GetBytes(standAddrHashString)
                );
                StringBuilder addrSb = new StringBuilder();
                for (int i = 0; i < standAddrTestHash.Length; i++)
                {
                    addrSb.Append(standAddrTestHash[i].ToString("x2"));
                }

                result = addrSb.ToString();
            }

            return result;
        }

        /// <summary>
        /// Generates a Hash Key based on address fields
        /// </summary>
        /// <param name="niLocation">The address fields</param>
        /// <returns>String hash of the address</returns>
        public string GetAddressHaskKey(NetworkIntelligenceApiV6Location niLocation)
        {
            string result = string.Empty;

            if (niLocation != null)
            {
                result =
                    HelperClass.cleanStringToAlphaNumeric(niLocation.Street)
                    + (
                        string.IsNullOrEmpty(niLocation.Street2)
                            ? ""
                            : " " + HelperClass.cleanStringToAlphaNumeric(niLocation.Street2)
                    )
                    + ","
                    + niLocation.City
                    + ","
                    + niLocation.State
                    + ","
                    + niLocation.Country;
                ;
            }

            return result;
        }

        /// <summary>
        /// Generates a Hash Key based on address fields
        /// </summary>
        /// <param name="standAddr">The Carrier Cache record with address fields</param>
        /// <returns>String hash of the address</returns>
        public string GetAddressHaskKey(StandardizedAddress standAddr)
        {
            string result = string.Empty;

            if (standAddr != null)
            {
                SHA256 mySha = SHA256.Create();
                var standAddrHashString =
                    standAddr.Address1
                    + standAddr.Address2
                    + standAddr.City
                    + standAddr.State
                    + standAddr.ZipCode
                    + standAddr.Country
                    + standAddr.CountryName
                    + standAddr.HouseNumber
                    + standAddr.StreetName
                    + standAddr.StreetSuffix
                    + standAddr.SuiteName
                    + standAddr.SuiteNumber
                    + standAddr.PreDirection
                    + standAddr.PostDirection
                    + standAddr.AddressExtras;
                var standAddrTestHash = mySha.ComputeHash(
                    Encoding.UTF8.GetBytes(standAddrHashString)
                );
                StringBuilder addrSb = new StringBuilder();
                for (int i = 0; i < standAddrTestHash.Length; i++)
                {
                    addrSb.Append(standAddrTestHash[i].ToString("x2"));
                }

                result = addrSb.ToString();
            }

            return result;
        }
    }

    /// <summary>
    /// Enums to connect a Carrier to specific Redis Database
    /// </summary>
    public class RedisEnums
    {
        /// <summary>
        /// Database Enums. Redis uses integers to index databases.
        /// </summary>
        public enum Databases
        {
            ATT, //Redis DB Index - 0
            BRIGHTSPEED, //Redis DB Index - 1
            COMCAST, //Redis DB Index - 2
            FRONTIER, //Redis DB Index - 3
            LUMEN, //Redis DB Index - 4
            SPECTRUM, //Redis DB Index - 5
            VERIZON, //Redis DB Index - 6
            VERIZONV2, //Redis DB Index - 7
            WINDSTREAM, //Redis DB Index - 8
            ATTV2, //Redis DB Index - 9
            NETWORKINTELLIGENCE, //Redis DB Index - 10
            BUILDINGSILVER, //Redis DB Index - 11            
            NoCarrier,
        }
    }

    /// <summary>
    /// Record of Carrier Cache Response
    /// </summary>
    public class CarrierDatabaseCacheRecord : StandardizedAddress
    {
        /// <summary>
        /// The API for the record
        /// </summary>
        public string API { get; set; }

        /// <summary>
        /// When it was first cached in the Database
        /// </summary>
        public DateTime CreateDate { get; set; }

        /// <summary>
        /// The raw API response
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public string ApiResponse { get; set; }
    }
}
