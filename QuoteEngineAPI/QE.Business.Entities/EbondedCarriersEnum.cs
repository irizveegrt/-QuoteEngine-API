using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public enum EbondedCarriersEnum
    {
        COMCAST,
        VERIZON,
        ATT,
        SPECTRUM,
        LUMEN,
        CENTURYLINK,
        BRIGHTSPEED,
        FRONTIER,
        NW_FIBER,
        WINDSTREAM,
        TELUS,
    }

    public static class EbondedCarriersEnumExtensions
    {
        public static string ToCarrierString(this EbondedCarriersEnum carrier)
        {
            return carrier.ToString().Replace("_", " "); // Replace underscores with spaces when converting to string
        }
    }
}
