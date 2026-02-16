using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The ConnectBaseMappingEvent class represents a event that occurs after a update is made to Connect Base Mapping record.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ConnectBaseMappingEvent : IntegrationBaseEvent
    {
        /// <summary>
        /// Gets or sets the RefreshCache property. This property represents request to refresh cache.
        /// </summary>       
        public bool RefreshCache { get; set; }
    }

    public class DIAMappingEvent : IntegrationBaseEvent
    {
        /// <summary>
        /// Gets or sets the RefreshCache property. This property represents request to refresh cache.
        /// </summary>       
        public bool RefreshCache { get; set; }
    }
}
