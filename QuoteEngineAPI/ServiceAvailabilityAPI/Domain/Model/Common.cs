using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Elastic.Apm.Api;

namespace Domain.Model
{

    /// <summary>
    /// Represents a request to check the availability of a service at a specific location.
    /// </summary>
    public class ServiceAvailabilityRequest
    {
        /// <summary>
        /// Gets or sets the ID of the request type. This ID is used to determine the type of service for which availability is being checked.
        /// </summary>
        /// <value>
        /// The ID of the request type.
        /// </value>
        public int RequestTypeID { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location product. This ID is used to identify the specific product for which a quote is being requested.
        /// </summary>
        /// <value>
        /// The ID of the quote request location product.
        /// </value>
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
        /// Tuple&lt;decimal, string&gt; speedAndUnit = HelperClass.GetSpeedAndUnit("3GB"); // Returns Tuple(3, "GB")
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


        /// <summary>
        /// Checks if the provided reference type object is not null.
        /// </summary>
        /// <param name="obj">The object to check for null.</param>
        /// <returns><c>true</c> if the object is not null; otherwise, <c>false</c>.</returns>
        public static bool NotNull(object obj)
        {
            return obj != null;
        }

        /// <summary>
        /// Checks if the provided nullable value type is not null.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The nullable value to check.</param>
        /// <returns><c>true</c> if the value is not null; otherwise, <c>false</c>.</returns>
        public static bool NotNull<T>(T? value) where T : struct
        {
            return value.HasValue;
        }

        /// <summary>
        /// Determines if the Company ID is A3 (null or empty) or if it is a Dev quote
        /// </summary>
        /// <param name="companyId"></param>
        /// <returns></returns>
        public static bool IsA3OrDev(string companyId) => string.IsNullOrEmpty(companyId) || StringHelper.CompareString(companyId, "Dev", ComparisonType.Equals);
    }
    /// <summary>
    /// Enum representing the types of service requests that can be made in the Quoting Engine.
    /// </summary>
    /// <remarks>
    /// This enum is used to specify the type of service request being made. The service request type is used to determine the appropriate actions and responses within the Quoting Engine.
    /// </remarks>
    public enum ServiceRequestType
    {
        /// <summary>
        /// Represents a request for an RFQ Easy Quote.
        /// </summary>
        RFQEasyQuote = 1,

        /// <summary>
        /// Represents a request for all quote details plus additional information.
        /// </summary>
        AllQuoteDetailsPlus = 2,

        /// <summary>
        /// Represents a request for network intelligence.
        /// </summary>
        NetworkIntelligence = 3,

        /// <summary>
        /// Represents a request for building silver service.
        /// </summary>
        BuildingSilver = 4,

        /// <summary>
        /// Represents a request for a national account prequalification.
        /// </summary>
        NationalAccountPrequal = 5,

        /// <summary>
        /// Represents a request for a Verizon prequalification.
        /// </summary>
        VerizonPrequal = 6,

        /// <summary>
        /// Represents a request for an AT&amp;T prequalification.
        /// </summary>
        AttPrequal = 7,

        /// <summary>
        /// Represents a request for a Spectrum prequalification.
        /// </summary>
        SpectrumPrequal = 8,

        /// <summary>
        /// Represents a request for a Lumen prequalification.
        /// </summary>
        LumenPrequal = 9,

        /// <summary>
        /// Represents a request for a Frontier prequalification.
        /// </summary>
        FrontierPrequal = 10,

        //Ziply has been decomissioned.
        ///// <summary>
        ///// Represents a request for a Ziply prequalification.
        ///// </summary>
        //ZiplyPrequal = 11,

        /// <summary>
        /// Represents a request for a Windstream prequalification.
        /// </summary>
        WindstreamPrequal = 12,

        /// <summary>
        /// The Mobility Gateway API used to Prequal Wireless Broadband
        /// </summary>
        MobilityGateway = 13,

        /// <summary>
        /// The Verizon FWA API for Wireless BB Prequal
        /// </summary>
        VerizonFWA = 14
    }

    /// <summary>
    /// Enum representing the internal source type. This is used to identify the source of the quote, whether it's from PIM or CMS.
    /// </summary>
    public enum InternalSourceType
    {
        /// <summary>
        /// Represents the PIM source type. PIM stands for Product Information Management.
        /// </summary>
        PIM = 1,

        /// <summary>
        /// Represents the CMS source type. CMS stands for Cost Management System.
        /// </summary>
        CMS = 2
    }

    /// <summary>
    /// Enum representing the access type. This is used to identify the type of internet access being quoted.
    /// </summary>
    public enum AccessType
    {
        /// <summary>
        /// Represents the DIA access type. DIA stands for Dedicated Internet Access.
        /// </summary>
        DIA,

        /// <summary>
        /// Represents the GSE access type.
        /// </summary>
        GSE,

        /// <summary>
        /// Represents the PIP access type. PIP stands for Private IP.
        /// </summary>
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

    /// <summary>
    /// Specifies the types of comparison operations.
    /// </summary>
    public enum ComparisonType
    {
        /// <summary>
        /// Indicates that the comparison should check for containment.
        /// </summary>
        Contains,

        /// <summary>
        /// Indicates that the comparison should check for equality.
        /// </summary>
        Equals
    }


    /// <summary>
    /// Provides helper methods for string operations.
    /// </summary>
    public class StringHelper
    {
        /// <summary>
        /// Compares two objects based on the specified comparison type and case sensitivity.
        /// </summary>
        /// <param name="mainString">The mainString to be compared.</param>
        /// <param name="searchString">The searchString to compare against the main object.</param>
        /// <param name="comparisonType">The type of comparison to perform.</param>
        /// <param name="caseSensitive">Determines whether the comparison is case-sensitive. Default is <c>false</c>.</param>
        /// <returns><c>true</c> if the comparison matches according to the specified comparison type; otherwise, <c>false</c>.</returns>
        public static bool CompareString(object mainString, object searchString, ComparisonType comparisonType, bool caseSensitive = false)
        {
            // Convert objects to strings
            string mainText = mainString?.ToString();
            string searchText = searchString?.ToString();

            // Check if either string is null
            if (mainText == null || searchText == null)
            {
                return false;
            }

            // Perform the comparison based on the enum value and case sensitivity
            StringComparison stringComparison = caseSensitive ? StringComparison.Ordinal : StringComparison.InvariantCultureIgnoreCase;

            // Perform the comparison based on the enum value
            switch (comparisonType)
            {
                case ComparisonType.Contains:
                    return mainText.Contains(searchText, stringComparison);

                case ComparisonType.Equals:
                    return mainText.Equals(searchText, stringComparison);

                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// The APM class provides methods to interact with the Elastic APM (Application Performance Monitoring) agent.
    /// It allows for starting and ending transactions and spans, as well as capturing exceptions within them.
    /// </summary>
    public class APM
    {
        public static ITransaction getCurrentTransaction() => Elastic.Apm.Agent.Tracer.CurrentTransaction;

        /// <summary>
        /// Starts a new transaction with the specified name and type.
        /// </summary>
        /// <param name="transactionName">The name of the transaction.</param>
        /// <param name="transactionType">The type of the transaction.</param>
        /// <returns>Returns an instance of <see cref="ITransaction"/> representing the started transaction.</returns>
        public static ITransaction getTransaction(string transactionName, string transactionType) =>
            Elastic.Apm.Agent.Tracer.StartTransaction(transactionName, transactionType);

        /// <summary>
        /// Starts a new span within the current transaction with the specified name and type.
        /// </summary>
        /// <param name="spanName">The name of the span.</param>
        /// <param name="spanType">The type of the span.</param>
        /// <returns>Returns an instance of <see cref="ISpan"/> representing the started span, or null if there is no current transaction.</returns>
        public static ISpan getSpan(string spanName, string spanType)
        {
            ISpan span = null;
            ITransaction currentTransaction = Elastic.Apm.Agent.Tracer.CurrentTransaction;

            if (currentTransaction != null)
            {
                span = currentTransaction.StartSpan(spanName, spanType);
            }

            return span;
        }

        /// <summary>
        /// Starts a new child span within the current span with the specified name and type.
        /// </summary>
        /// <param name="spanName">The name of the child span.</param>
        /// <param name="spanType">The type of the child span.</param>
        /// <returns>Returns an instance of <see cref="ISpan"/> representing the started child span, or null if there is no current span.</returns>
        public static ISpan getChildSpan(string spanName, string spanType)
        {
            ISpan childSpan = null;
            ISpan currentSpan = Elastic.Apm.Agent.Tracer.CurrentSpan;

            if (currentSpan != null)
            {
                childSpan = currentSpan.StartSpan(spanName, spanType);
            }

            return childSpan;
        }

        /// <summary>
        /// Ends the specified span.
        /// </summary>
        /// <param name="span">The span to end.</param>
        public static void endSpan(ISpan span)
        {
            if (span != null)
            {
                span.End();
            }
        }

        /// <summary>
        /// Captures an exception within the specified span.
        /// </summary>
        /// <param name="span">The span in which to capture the exception.</param>
        /// <param name="ex">The exception to capture.</param>
        public static void spanCaptureException(ISpan span, Exception ex)
        {
            if (span != null)
            {
                span.CaptureException(ex);
            }
        }

        /// <summary>
        /// Ends the specified transaction.
        /// </summary>
        /// <param name="transaction">The transaction to end.</param>
        public static void endTransaction(ITransaction transaction)
        {
            if (transaction != null)
            {
                transaction.End();
            }
        }

        /// <summary>
        /// Captures an exception within the specified transaction.
        /// </summary>
        /// <param name="transaction">The transaction in which to capture the exception.</param>
        /// <param name="ex">The exception to capture.</param>
        public static void transactionCaptureException(ITransaction transaction, Exception ex)
        {
            if (transaction != null)
            {
                transaction.CaptureException(ex);
            }
        }
    }

}
