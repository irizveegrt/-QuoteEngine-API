using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Redis Model class for interacting with the Redis Carrier Cache
    /// </summary>
    public class RedisModel
    {
        /// <summary>
        /// The current Database represented as an Enum
        /// </summary>
        public RedisEnums.Databases currentDatabase { get; set; }

        /// <summary>
        /// Generates a Hash Key based on address fields
        /// </summary>
        /// <param name="standAddr">The Carrier Cache record with address fields</param>
        /// <returns>String hash of the address</returns>
        public string GetAddressHaskKey(CarrierDatabaseCacheRecord standAddr)
        {
            string result = string.Empty;

            if (standAddr != null)
            {
                SHA256 mySha = SHA256.Create();
                var standAddrHashString = 
                    standAddr.Address1 +
                    standAddr.Address2 +
                    standAddr.City +
                    standAddr.State +
                    standAddr.ZipCode +
                    standAddr.Country +
                    standAddr.CountryName +
                    standAddr.HouseNumber +
                    standAddr.StreetName +
                    standAddr.StreetSuffix +
                    standAddr.SuiteName +
                    standAddr.SuiteNumber +
                    standAddr.PreDirection +
                    standAddr.PostDirection +
                    standAddr.AddressExtras
                ;
                var standAddrTestHash = mySha.ComputeHash(Encoding.UTF8.GetBytes(standAddrHashString));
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
            ATT,
            BRIGHTSPEED,
            COMCAST,
            FRONTIER,
            LUMEN,
            SPECTRUM,
            VERIZON,
            VERIZONV2,
            WINDSTREAM,
            NoCarrier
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
        public string ApiResponse { get; set; }
    }
}
