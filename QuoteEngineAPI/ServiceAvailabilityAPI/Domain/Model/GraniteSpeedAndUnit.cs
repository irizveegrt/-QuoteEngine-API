using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Broadband PIM Details for specific Vendor and Speeds
    /// </summary>
    public class BBPimDetails
    {
        /// <summary>
        /// The vendor for PIM, IE: Comcast
        /// </summary>
        public string vendor { get; set; }

        /// <summary>
        /// The download unit
        /// </summary>
        public GraniteSpeedAndUnit download { get; set; }

        /// <summary>
        /// The upload unit
        /// </summary>
        public GraniteSpeedAndUnit upload { get; set; }
    }

    /// <summary>
    /// Custom class for Granite Speed with the unit value stored and KBPS calculated for usage accordingly
    /// </summary>
    public class GraniteSpeedAndUnit
    {
        /// <summary>
        /// Main constructor for class, takes in string speed as such: 10M, 10 MBPS, 1.25G, or 5 GBPS etc.
        /// </summary>
        /// <param name="input"></param>
        public GraniteSpeedAndUnit(string input)
        {
            this.input = input;

            if (!string.IsNullOrEmpty(this.input))
            {
                getSpeedAndUnit();
            }
            else
            {
                speed = 0;
                speedInKbps = 0;
                speedInMbps = 0;
                speedInGbps = 0;
            }
        }

        /// <summary>
        /// For when the input is already in decimal and a unit type is specified
        /// </summary>
        /// <param name="input"></param>
        /// <param name="unit"></param>
        public GraniteSpeedAndUnit(string input, string unit)
        {
            this.input = input;
            this.unit = unit;

            if (!string.IsNullOrEmpty(this.input) && !string.IsNullOrEmpty(this.unit))
            {
                getSpeedAndUnit();
            }
            else
            {
                speed = 0;
                speedInKbps = 0;
                speedInMbps = 0;
                speedInGbps = 0;
                Console.WriteLine("Zero'd out");
            }
        }

        /// <summary>
        /// Internal function to parse the inputted string and get the numeric/decimal speed and the unit value as a string. Calls Convert to KBPS if a decimal was parsed.
        /// </summary>
        private void getSpeedAndUnit()
        {
            string pattern = @"^(\d+(?:\.\d+)?)\s*([KMG](?:BPS)?)$";
            var mySplit = Regex.Match(input, pattern, RegexOptions.IgnoreCase);
            decimal outSpeed;

            if (!string.IsNullOrEmpty(unit) && decimal.TryParse(input, out outSpeed))
            {
                if (unit.ToUpper().Contains("M"))
                {
                    unit = "M";
                }
                else if (unit.ToUpper().Contains("G"))
                {
                    unit = "G";
                }
                else if (unit.ToUpper().Contains("K"))
                {
                    unit = "K";
                }

                speed = outSpeed;
                convertToKbps();
                convertToMbps();
                convertToGbps();
            }
            else if (mySplit.Success && mySplit.Groups.Count >= 3)
            {
                unit = mySplit.Groups[2].ToString().ToUpper();

                if (decimal.TryParse(mySplit.Groups[1].ToString(), out outSpeed))
                {
                    speed = outSpeed;

                    convertToKbps();
                    convertToMbps();
                    convertToGbps();
                }
            }
        }

        /// <summary>
        /// Internal function called automatically if a speed, numeric/decimal was parsed from the string. Calculates the KBPS based on the unit.
        /// </summary>
        private void convertToKbps()
        {
            if (unit.Contains("M"))
            {
                if (speed > 1000)
                {
                    speedInKbps = speed / 1000 * 1024 * 1024;
                }
                else
                {
                    speedInKbps = speed * 1024;
                }
            }
            else if (unit.Contains("G"))
            {
                speedInKbps = speed * 1024 * 1024;
            }
            else if (unit.Contains("K"))
            {
                speedInKbps = speed;
            }
        }

        /// <summary>
        /// Internal function called automatically if a speed, numeric/decimal was parsed from the string. Calculates the MBPS based on the unit.
        /// </summary>
        private void convertToMbps()
        {
            if (unit.Contains("M"))
            {
                speedInMbps = speed;
            }
            else if (unit.Contains("G"))
            {
                speedInMbps = speed * 1000;
            }
            else if (unit.Contains("K"))
            {
                speedInMbps = speed / 1000;
            }
        }

        /// <summary>
        /// Internal function called automatically if a speed, numeric/decimal was parsed from the string. Calculates the GBPS based on the unit.
        /// </summary>
        private void convertToGbps()
        {
            if (unit.Contains("M"))
            {
                speedInGbps = speed / 1000;
            }
            else if (unit.Contains("G"))
            {
                speedInGbps = speed;
            }
            else if (unit.Contains("K"))
            {
                speedInGbps = speed / 1000000;
            }
        }

        /// <summary>
        /// Returns the speed value in KBPS
        /// </summary>
        public decimal getSpeedInKbps()
        {
            return speedInKbps;
        }

        /// <summary>
        /// Returns the speed value in MBPS
        /// </summary>
        public decimal getSpeedInMbps()
        {
            return speedInMbps;
        }

        /// <summary>
        /// Returns the speed value in GBPS
        /// </summary>
        public decimal getSpeedInGbps()
        {
            return speedInGbps;
        }

        /// <summary>
        /// The original input string
        /// </summary>
        public string input { get; set; }

        /// <summary>
        /// The parsed number from input string in decimal form
        /// </summary>
        public decimal speed { get; set; }

        /// <summary>
        /// Private variable that is the Kbps value
        /// </summary>
        private decimal speedInKbps { get; set; }

        /// <summary>
        /// Private variable that is the Mbps value
        /// </summary>
        private decimal speedInMbps { get; set; }

        /// <summary>
        /// Private variable that is the Gbps value
        /// </summary>
        private decimal speedInGbps { get; set; }

        /// <summary>
        /// The unit value of the speed variable, IE: Kbps, Mbps, Gbps etc.
        /// </summary>
        public string unit { get; set; }
    }
}
