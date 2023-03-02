using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Domain.Model
{

    public class ServiceAvailabilityRequest
    {
        public int RequestTypeID { get; set; }
        public int QuoteRequestLocationProductID { get; set; }
    }

    public static class HelperClass
    {
        public static Tuple<decimal, string> GetSpeedAndUnit(string valueNoSpace)
        {
            decimal num = 0;
            string unit = "";
            Regex reg = new Regex(@"([\d|\.]*)(\w*)");
            if (valueNoSpace != null)
            {
                MatchCollection matches = reg.Matches(valueNoSpace);
                foreach (Match match in matches)
                {
                    if (match.Success)
                    {
                        GroupCollection groups = match.Groups;
                        num = decimal.Parse(groups[1].Value);
                        unit = groups[2].Value.ToString();
                        break;
                    }
                }
            }
            return Tuple.Create(num, unit);

        }

        public static string cleanStringToAlphaNumeric(string value)
        {
            string pattern = @"[^a-zA-Z0-9\s]+";
            string replacement = "";
            Regex rgx = new Regex(pattern);
            string result = rgx.Replace(value, replacement);
            return Regex.Replace(result, @"\s{2,}", " ").Trim(); // Removes double spaces
        }

        public static string cleanStringToNumeric(string value)
        {
            return Regex.Replace(value, @"\D", "");
        }

        public static bool IsValidJson(string json)
        {
            try
            {
                JToken.Parse(json);
                return true;
            }
            catch (JsonReaderException ex)
            {
                // Exception thrown when JSON is not valid
                throw new JsonReaderException($"Error Parsing JSON: {ex.Message} | Data: ${json}");
            }
        }

    }
    public enum ServiceRequestType
    {
        RFQEasyQuote = 1,
        AllQuoteDetailsPlus = 2,
        NetworkIntelligence =3,
        BuildingSilver =4,
        NationalAccountPrequal=5,
        VerizonPrequal = 6,
        AttPrequal = 7,
        SpectrumPrequal = 8,
        LumenPrequal = 9,
        FrontierPrequal = 10,
        ZiplyPrequal = 11,
        WindstreamPrequal = 12
    }

    public enum InternalSourceType
    {
        PIM = 1,
        CMS = 2
    }

    public enum AccessType
    {
        DIA,
        GSE,
        PIP
    }

    public static class LoggingUtils
    {
        public static string GetCallerName([CallerMemberName] string callerName = "")
        {
            return callerName;
        }
    }
}
