using System;
using System.Collections.Generic;
using System.Linq;
using static DomainQE.Models.Shared;

namespace Domain.Model
{
    /// <summary>
    /// Class for Sub Location Units like Suite, Room, etc.
    /// </summary>
    public class SubLocationUnit
    {
        /// <summary>
        /// Constructor that sets the Unit Type and Value
        /// </summary>
        /// <param name="inputType"></param>
        /// <param name="inputValue"></param>
        public SubLocationUnit(string inputType, string inputValue)
        {
            UnitType = inputType;
            UnitValue = inputValue;
        }

        /// <summary>
        /// Type of Unit, IE: Ste, Room etc.
        /// </summary>
        public string UnitType { get; set; }

        /// <summary>
        /// The value of the Unit, A, 102 etc.
        /// </summary>
        public string UnitValue { get; set; }
    }

    /// <summary>
    /// Holds the various sub locations of an address
    /// </summary>
    public class SubLocation
    {
        /// <summary>
        /// Constructor to initialize the values and load the accordingly.
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="suiteNumber"></param>
        /// <param name="addressExtras"></param>
        public SubLocation(string suiteName, string suiteNumber, string addressExtras)
        {
            loadValues(suiteName, suiteNumber, addressExtras);
        }

        /// <summary>
        /// Constructor to initialize the values and load the accordingly.
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="suiteNumber"></param>
        /// <param name="addressExtras"></param>
        public SubLocation(string suiteName, string suiteNumber, string addressExtras, bool toAddressLine)
        {
            loadValues(suiteName, suiteNumber, addressExtras);

            if (toAddressLine)
            {
                ToAddressLine();
            }
        }

        /// <summary>
        /// Type of Structure, IE: Bldg, Pier, Basement
        /// </summary>
        public string StructureType { get; set; }

        /// <summary>
        /// Value of for Structure, IE: 2, 23A
        /// </summary>
        public string StructureValue { get; set; }

        /// <summary>
        /// Type of Level, IE: Floor, FRNT, Side
        /// </summary>
        public string LevelType { get; set; }

        /// <summary>
        /// Value of IE Floor: 2
        /// </summary>
        public string LevelValue { get; set; }

        /// <summary>
        /// List of Units, could be: Ste A, Ste 125 Rm A etc.
        /// </summary>
        public List<SubLocationUnit> Units { get; set; } = new List<SubLocationUnit>();

        protected string SingeAddressLine { get; set; }

        public string AddressLine()
        {
            return SingeAddressLine;
        }

        public string debugString()
        {
            string returnString = string.Empty;

            returnString += $"Struct Type: {StructureType}\n";
            returnString += $"Struct Value: {StructureValue}\n";
            returnString += $"Level Type: {LevelType}\n";
            returnString += $"Level Value: {LevelValue}\n";
            foreach (var unit in Units)
            {
                returnString += $"Unit Type: {unit.UnitType}\n";
                returnString += $"Unit Value: {unit.UnitValue}\n";
            }

            return returnString;
        }

        /// <summary>
        /// Returns the Sub Location informatin parsed to a single address line
        /// </summary>
        /// <returns>The Sub Locations as a single string, IE for Address line 2</returns>
        public string ToAddressLine()
        {
            string result = string.Empty;

            if (!string.IsNullOrEmpty(StructureType) && !string.IsNullOrEmpty(StructureValue))
            {
                result += $"{StructureType} {StructureValue}";
            }

            if (!string.IsNullOrEmpty(LevelType) && !string.IsNullOrEmpty(LevelValue))
            {
                if (!string.IsNullOrEmpty(result))
                {
                    result += " ";
                }
                result += $"{LevelType} {LevelValue}";
            }

            if (Units != null && Units.Count() > 0)
            {
                foreach (var unit in Units)
                {
                    if (!string.IsNullOrEmpty(unit.UnitType) && !string.IsNullOrEmpty(unit.UnitValue))
                    {
                        if (!string.IsNullOrEmpty(result))
                        {
                            result += " ";
                        }
                        result += $"{unit.UnitType} {unit.UnitValue}";
                    }
                }
            }

            SingeAddressLine = result;

            return result;
        }

        /// <summary>
        /// List of Valid Structure Types
        /// </summary>
        protected static readonly List<string> TypesOfStructures = new List<string> {
            "PIER",
            "BSMT",
            "BLDG",
            "LOT"
        };
        
        /// <summary>
        /// List of Valid Level Types
        /// </summary>
        protected static readonly List<string> TypesOfLevels = new List<string> {
            "FLOOR",
            "FLR",
            "FL",
            "FRNT",
            "HNGR",
            "LOWR",
            "REAR",
            "SIDE",
            "UPPER",
            "UPPR",
        };

        /// <summary>
        /// List of Valid Unit Types
        /// </summary>
        protected static readonly List<string> TypesOfUnits = new List<string> {
            "SUITE",
            "STE",
            "ST",
            "UNIT",
            "APT",
            "KEY",
            "LBBY",
            "PH",
            "RM",
            "OFC"
        };

        /// <summary>
        /// Loads the values into the Sub Location Types and Values accordingly
        /// </summary>
        /// <param name="suiteName">IE: Ste</param>
        /// <param name="suiteNumber">Value of Ste, IE: 250</param>
        /// <param name="addressExtras">Anything extra from Melissa Data, IE: Fl 1 Ste 2</param>
        public void loadValues(string suiteName, string suiteNumber, string addressExtras)
        {
            if (
                !string.IsNullOrEmpty(suiteName)
                && !string.IsNullOrEmpty(suiteNumber)
            )
            {
                GetSuiteTypeAndValue(suiteName, suiteNumber);
            }

            if (!string.IsNullOrEmpty(addressExtras))
            {
                GetAddressExtrasTypeAndValue(addressExtras);
            }
        }

        /// <summary>
        /// Parses and Loads the Suite Fields
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="suiteValue"></param>
        private void GetSuiteTypeAndValue(string suiteName, string suiteValue)
        {
            string subLocationType = string.Empty;
            string subLocationValue = string.Empty;

            // Check Struct -> Level -> Unit
            if (TypesOfStructures.Any(x => x.ToUpper() == suiteName.ToUpper()))
            {
                StructureType = suiteName;
                StructureValue = suiteValue;
            }
            else if (TypesOfLevels.Any(x => x.ToUpper() == suiteName.ToUpper()))
            {
                LevelType = suiteName;
                LevelValue = suiteValue;
            }
            else if (TypesOfUnits.Any(x => x.ToUpper() == suiteName.ToUpper()))
            {
                Units.Add(
                    new SubLocationUnit(suiteName, suiteValue)
                );
            }
        }

        /// <summary>
        /// Parses and Loads the Address Extras
        /// </summary>
        /// <param name="addressExtras"></param>
        private void GetAddressExtrasTypeAndValue(string addressExtras)
        {
            string subLocationType = string.Empty;
            string subLocationValue = string.Empty;
            addressExtras = addressExtras.ToUpper();

            var foundStruct = TypesOfStructures.Where(s => StringHelper.CompareString(addressExtras, s, StringHelper.ComparisonType.Contains)).FirstOrDefault();
            var foundLevel = TypesOfLevels.Where(s => StringHelper.CompareString(addressExtras, s, StringHelper.ComparisonType.Contains)).FirstOrDefault();
            var foundUnit = TypesOfUnits.Where(s => StringHelper.CompareString(addressExtras, s, StringHelper.ComparisonType.Contains)).FirstOrDefault();

            // Check Struct -> Level -> Unit
            if (foundStruct != null)
            {
                string replacedAddressExtras = addressExtras.Replace(foundStruct, "").Trim();
                var replacedExtraSplit = replacedAddressExtras.Split(" ", StringSplitOptions.TrimEntries).ToList();
                replacedExtraSplit.RemoveAll(x => string.IsNullOrEmpty(x));

                if (replacedExtraSplit.Count > 0)
                {
                    StructureType = foundStruct;
                    StructureValue = replacedExtraSplit[0];
                    replacedExtraSplit.RemoveAt(0);

                    if (replacedExtraSplit.Count == 2)
                    {
                        addressExtras = $"{replacedExtraSplit[0]} {replacedExtraSplit[1]}";
                    }
                }
            }

            if (foundLevel != null)
            {
                string replacedAddressExtras = addressExtras.Replace(foundLevel, null).Trim();
                var replacedExtraSplit = replacedAddressExtras.Split(" ", StringSplitOptions.TrimEntries).ToList();
                replacedExtraSplit.RemoveAll(x => string.IsNullOrEmpty(x));

                if (replacedExtraSplit.Count > 0)
                {
                    LevelType = foundLevel;
                    LevelValue = replacedExtraSplit[0];
                    replacedExtraSplit.RemoveAt(0);

                    if (replacedExtraSplit.Count == 2)
                    {
                        addressExtras = $"{replacedExtraSplit[0]} {replacedExtraSplit[1]}";
                    }
                }
            }

            if (foundUnit != null)
            {
                string replacedAddressExtras = addressExtras.Replace(foundUnit, "").Trim();
                var replacedExtraSplit = replacedAddressExtras.Split(" ", StringSplitOptions.TrimEntries).ToList();
                replacedExtraSplit.RemoveAll(x => string.IsNullOrEmpty(x));

                if (replacedExtraSplit.Count > 0)
                {
                    Units.Add(
                        new SubLocationUnit(foundUnit, replacedExtraSplit[0])
                    );
                    replacedExtraSplit.RemoveAt(0);

                    if (replacedExtraSplit.Count == 2)
                    {
                        addressExtras = $"{replacedExtraSplit[0]} {replacedExtraSplit[1]}";
                    }
                }
            }
        }
    }
}
