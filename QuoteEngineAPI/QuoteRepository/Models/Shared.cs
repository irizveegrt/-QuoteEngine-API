using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    /// <summary>
    /// Shared class between all QE API/Projects etc.
    /// </summary>
    public class Shared
    {
        /// <summary>
        /// Determines if the Company ID is A3 (null or empty) or if it is a Dev quote
        /// </summary>
        /// <param name="companyId"></param>
        /// <returns></returns>
        public static bool IsA3OrDev(string companyId) =>
            string.IsNullOrEmpty(companyId)
            || StringHelper.CompareString(companyId, "Dev", StringHelper.ComparisonType.Equals)
            || StringHelper.CompareString(companyId, "A3", StringHelper.ComparisonType.Equals);

        /// <summary>
        /// Provides helper methods for string operations.
        /// </summary>
        public class StringHelper
        {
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
                Equals,
            }

            /// <summary>
            /// Compares two objects based on the specified comparison type and case sensitivity.
            /// </summary>
            /// <param name="mainString">The mainString to be compared.</param>
            /// <param name="searchString">The searchString to compare against the main object.</param>
            /// <param name="comparisonType">The type of comparison to perform.</param>
            /// <param name="caseSensitive">Determines whether the comparison is case-sensitive. Default is <c>false</c>.</param>
            /// <returns><c>true</c> if the comparison matches according to the specified comparison type; otherwise, <c>false</c>.</returns>
            public static bool CompareString(
                object mainString,
                object searchString,
                ComparisonType comparisonType,
                bool caseSensitive = false
            )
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
                StringComparison stringComparison = caseSensitive
                    ? StringComparison.Ordinal
                    : StringComparison.InvariantCultureIgnoreCase;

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
        /// The Quote Type ENUM, represents different quoting processes
        /// </summary>
        public enum QuoteType
        {
            /// <summary>
            /// Quotes from A3 part of Salesforce
            /// </summary>
            A3,

            /// <summary>
            /// Quotes from External Partners with a Company ID
            /// </summary>
            External,

            /// <summary>
            /// The Granite app G360 used by Access Express
            /// </summary>
            G360,

            /// <summary>
            /// Quote Update or Vendor Customization to update an existing quote
            /// </summary>
            QuoteUpdate,

            /// <summary>
            /// Epik Wireline Access quotes
            /// </summary>
            Epik,

            /// <summary>
            /// Quotes from OneIntake part of Salesforce
            /// </summary>
            OneIntake,
        }

        static public class MobilityAccessoryParser
        {
            public static string Serialize(List<MobilityAccessory> mobilityAsseccories)
            {
                string result = string.Empty;

                foreach (var asseccory in mobilityAsseccories)
                {
                    if (!string.IsNullOrEmpty(asseccory?.quoteOptionId) && !string.IsNullOrEmpty(asseccory?.productCode) && !string.IsNullOrEmpty(asseccory?.productGroup))
                    {
                        string newAsseccory = $"{asseccory.productCode};{asseccory.productGroup}||{asseccory.quoteOptionId}";

                        result += $"{(result.Length > 0 ? "," : null)}{newAsseccory}";
                    }
                }

                return result;
            }

            public static List<MobilityAccessory> Deserialize(string stringAsseccories)
            {
                List<MobilityAccessory> result = new List<MobilityAccessory>();

                var asseccorySplit = stringAsseccories != null ? stringAsseccories.Split(",", StringSplitOptions.TrimEntries) : null;

                if (asseccorySplit != null && asseccorySplit.Length > 0)
                {
                    //[0]box;purchased||12345
                    //[1]=antenna;financed||987
                    foreach (var item in asseccorySplit)
                    {
                        if (!string.IsNullOrEmpty(item))
                        {
                            //item=box;purchased||12345
                            var pipeSplit = item.Split("||");
                            if (pipeSplit != null && pipeSplit.Length == 2)
                            {
                                var semicolonSplit = pipeSplit[0].Split(";");
                                var id = pipeSplit[1];

                                if (semicolonSplit != null && semicolonSplit.Length == 2)
                                {
                                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(semicolonSplit[0]) && !string.IsNullOrEmpty(semicolonSplit[1]))
                                        result.Add(new MobilityAccessory()
                                        {
                                            quoteOptionId = id,
                                            productCode = semicolonSplit[0],
                                            productGroup = semicolonSplit[1]
                                        });
                                }
                            }
                        }
                    }
                }

                return result;
            }
        }
    }
}
