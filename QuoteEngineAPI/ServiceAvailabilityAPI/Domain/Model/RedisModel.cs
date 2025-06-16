using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    public class RedisModel
    {
        public RedisEnums redisEnums { get; set; }

        public RedisEnums.Databases currentDatabase { get; set; }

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

    public class RedisEnums
    {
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

    public class CarrierDatabaseCacheRecord : StandardizedAddress
    {
        public string API { get; set; }

        public string ApiResponse { get; set; }
    }
}
