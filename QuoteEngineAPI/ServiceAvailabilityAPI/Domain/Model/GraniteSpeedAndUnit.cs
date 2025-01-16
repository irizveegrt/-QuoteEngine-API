using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Custom class for Granite Speed with the unit value stored and KBPS calculated for usage accordingly
    /// </summary>
    class GraniteSpeedAndUnit
    {
        /// <summary>
        /// Main constructor for class, takes in string speed as such: 10M, 10 MBPS, 1.25G, or 5 GBPS etc.
        /// </summary>
        /// <param name="input"></param>
        public GraniteSpeedAndUnit(string input)
        {
            this.input = input;

            if (!string.IsNullOrEmpty(input))
            {
                getSpeedAndUnit();
            }
        }

        /// <summary>
        /// Internal function to parse the inputted string and get the numeric/decimal speed and the unit value as a string. Calls Convert to KBPS if a decimal was parsed.
        /// </summary>
        private void getSpeedAndUnit()
        {
            string pattern = @"^(\d+(?:\.\d+)?)\s*([KMG](?:BPS)?)$";

            var mySplit = Regex.Match(input, pattern, RegexOptions.IgnoreCase);

            if (mySplit.Success && mySplit.Groups.Count >= 3)
            {
                unit = mySplit.Groups[2].ToString().ToUpper();

                if (decimal.TryParse(mySplit.Groups[1].ToString(), out decimal outSpeed))
                {
                    speed = outSpeed;

                    convertToKbps();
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
            else
            {
                speedInKbps = speed * 1024 * 1024;
            }
        }

        /// <summary>
        /// Returns the speed value in KBPS
        /// </summary>
        /// <returns></returns>
        public decimal getSpeedInKbps()
        {
            return speedInKbps;
        }

        public string input { get; set; }
        public decimal speed { get; set; }
        private decimal speedInKbps { get; set; }
        public string unit { get; set; }
    }
}
