using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    /// <summary>
    /// The 'LocationDB' class represents a location in the database.
    /// </summary>
    /// <remarks>
    /// This class is used to map the location data from the database to the application.
    /// </remarks>
    public class LocationDB
    {
        /// <summary>
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        /// <value>
        /// The ID of the quote request location.
        /// </value>
        public int QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        /// <value>
        /// The name of the location.
        /// </value>
        public string LocationName { get; set; }

        /// <summary>
        /// Gets or sets the address of the location.
        /// </summary>
        /// <value>
        /// The address of the location.
        /// </value>
        public string LocationAddress { get; set; }

        /// <summary>
        /// Gets or sets the building or apartment number of the location.
        /// </summary>
        /// <value>
        /// The building or apartment number of the location.
        /// </value>
        public string BuildingApt { get; set; }

        /// <summary>
        /// Gets or sets the floor or suite number of the location.
        /// </summary>
        /// <value>
        /// The floor or suite number of the location.
        /// </value>
        public string FloorSuite { get; set; }

        /// <summary>
        /// Gets or sets the city of the location.
        /// </summary>
        /// <value>
        /// The city of the location.
        /// </value>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the location.
        /// </summary>
        /// <value>
        /// The state of the location.
        /// </value>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the location.
        /// </summary>
        /// <value>
        /// The zip code of the location.
        /// </value>
        public string ZipCode { get; set; }
    }
}
