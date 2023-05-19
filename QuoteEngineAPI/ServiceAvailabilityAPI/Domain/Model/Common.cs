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

    /// <summary>
    /// A helper class containing utility functions for string manipulation and validation.
    /// </summary>
    public static class HelperClass
    {
        /// <summary>
        /// Extracts the speed and unit from a given string by using regular expressions.
        /// </summary>
        /// <param name="valueNoSpace">The input string containing the speed and unit without any spaces (e.g. "3GB").</param>
        /// <returns>A Tuple containing the extracted speed as a decimal and the unit as a string (e.g. Tuple(3, "GB")).</returns>
        /// <remarks>
        /// This function is useful for parsing strings that represent data speeds or sizes, such as in a mobility plan.
        /// Example usage:
        /// Tuple<decimal, string> speedAndUnit = HelperClass.GetSpeedAndUnit("3GB"); // Returns Tuple(3, "GB")
        /// </remarks>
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

        /// <summary>
        /// Cleans the input string by removing all non-alphanumeric characters and reducing multiple spaces to single spaces.
        /// </summary>
        /// <param name="value">The input string to be cleaned.</param>
        /// <returns>A cleaned string containing only alphanumeric characters and single spaces.</returns>
        public static string cleanStringToAlphaNumeric(string value)
        {
            string pattern = @"[^a-zA-Z0-9\s]+";
            string replacement = "";
            Regex rgx = new Regex(pattern);
            string result = rgx.Replace(value, replacement);
            return Regex.Replace(result, @"\s{2,}", " ").Trim(); // Removes double spaces
        }

        /// <summary>
        /// Cleans the input string by removing all non-numeric characters and returns the cleaned numeric string.
        /// </summary>
        /// <param name="value">The input string containing numeric and non-numeric characters.</param>
        /// <returns>A string containing only numeric characters from the input string.</returns>
        public static string cleanStringToNumeric(string value)
        {
            return Regex.Replace(value, @"\D", "");
        }

        /// <summary>
        /// Determines if the given string is a valid JSON.
        /// </summary>
        /// <param name="json">The string to be checked for JSON validity.</param>
        /// <returns>Returns true if the string is a valid JSON, otherwise throws a JsonReaderException with a detailed error message.</returns>
        /// <exception cref="JsonReaderException">Thrown when the input string is not a valid JSON, with a detailed error message and the invalid JSON data.</exception>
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

    /// <summary>
    /// A utility class containing methods related to logging.
    /// </summary>
    public static class LoggingUtils
    {
        /// <summary>
        /// Retrieves the name of the calling method or property.
        /// </summary>
        /// <param name="callerName">The name of the calling method or property. This parameter is automatically populated by the compiler with the CallerMemberName attribute.</param>
        /// <returns>A string containing the name of the calling method or property.</returns>
        public static string GetCallerName([CallerMemberName] string callerName = "")
        {
            return callerName;
        }
    }
}
