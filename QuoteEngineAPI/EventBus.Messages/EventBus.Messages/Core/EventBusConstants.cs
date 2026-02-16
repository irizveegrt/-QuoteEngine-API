using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Core
{
    /// <summary>
    /// A static class that contains constant string values representing the names of various queues used in the event bus system.
    /// </summary>
    public static class EventBusConstants
    {
        /// <summary>
        /// Represents the name of the address queue.
        /// </summary>
        public const string AddressQueue = "address-queue";

        /// <summary>
        /// Represents the name of the DIA service queue.
        /// </summary>
        public const string ServiceDIAQueue = "dia-queue";

        /// <summary>
        /// Represents the name of the high priority DIA service queue.
        /// </summary>
        public const string ServiceDIAHPQueue = "dia-queue-high-priority";

        /// <summary>
        /// Represents the name for the interal G360 App in the DIA service queue.
        /// </summary>
        public const string ServiceDIAG360Queue = "dia-queue-g360";

        /// <summary>
        /// The queue used to update quote request in DIA
        /// </summary>
        public const string ServiceDIAUpdateQueue = "dia-update-queue";

        /// <summary>
        /// OneIntake DIA queue
        /// </summary>
        public const string OneIntakeDIAQueue = "oneintake-dia-queue";

        /// <summary>
        /// OneIntake Broadband queue
        /// </summary>
        public const string OneIntakeBBQueue = "oneintake-bb-queue";

        /// <summary>
        /// OneIntake Epik queue
        /// </summary>
        public const string OneIntakeEpikQueue = "oneintake-epik-queue";

        /// <summary>
        /// Represents the name of the address response queue.
        /// </summary>
        public const string AddressResponseQueue = "address-queue-response";

        /// <summary>
        /// Represents the name of the DIA service response queue.
        /// </summary>
        public const string ServiceResponseDIAQueue = "dia-queue-response";

        /// <summary>
        /// Represents the name of the BB service queue.
        /// </summary>
        public const string ServiceBBQueue = "bb-queue";

        /// <summary>
        /// Represents the name of the high priority BB service queue.
        /// </summary>
        public const string ServiceBBHPQueue = "bb-queue-high-priority";

        /// <summary>
        /// Represents the name of the granite g360 BB service queue.
        /// </summary>
        public const string ServiceBBG360Queue = "bb-queue-g360";

        /// <summary>
        /// Represents the name of the BB service response queue.
        /// </summary>
        public const string ServiceResponseBBQueue = "bb-queue-response";

        /// <summary>
        /// The queue used to update quote request in BB
        /// </summary>
        public const string ServiceBBUpdateQueue = "bb-update-queue";

        /// <summary>
        /// Represents the name of the POTS service queue.
        /// </summary>
        public const string ServicePOTSQueue = "POTS-queue";

        /// <summary>
        /// Represents the name of the POTS service response queue.
        /// </summary>
        public const string ServiceResponsePOTSQueue = "POTS-queue-response";

        /// <summary>
        /// Represents the name of the consolidated service response queue.
        /// </summary>
        public const string ServiceResponseQueue = "Consolidated-queue-response";

        /// <summary>
        /// Represents the name of the equipment service queue.
        /// </summary>
        public const string ServiceEqupimentQueue = "equ-queue";

        /// <summary>
        /// Represents the name of the grid service queue.
        /// </summary>
        public const string ServiceGridQueue = "grid-queue";

        /// <summary>
        /// Represents the name of the VOIP service queue.
        /// </summary>
        public const string ServiceVoipQueue = "VOIP-queue";

        /// <summary>
        /// Represents the name of the mobility service queue.
        /// </summary>
        public const string ServiceMobilityQueue = "Mobility-queue";

        /// <summary>
        /// Represents the name of the VOC service queue.
        /// </summary>
        public const string ServiceVOCQueue = "voc-queue";

        /// <summary>
        /// Represents the name of the resumable queue.
        /// </summary>
        public const string ResumableQueue = "resumable-queue";

        /// <summary>
        /// Represents the name of the resumable response queue.
        /// </summary>
        public const string ResumableResponseQueue = "resumable-response-queue";

        /// <summary>
        /// Represents the name of the DIA resumable queue.
        /// </summary>
        public const string DIAResumableQueue = "dia-resumable-queue";

        /// <summary>
        /// Represents the name of the edge boot queue.
        /// </summary>
        public const string EdgeBootQueue = "edge-boot-queue";

        /// <summary>
        /// Represents the name for the Epik queue in Rabbit MQ
        /// </summary>
        public const string EpikQueue = "epik-queue";

        /// <summary>
        /// Represents the name for the Connect Base Mapping queue in Rabbit MQ
        /// </summary>
        public const string ConnectBaseMappingQueue = "connect-base-mapping-queue";

        /// <summary>
        /// Represents the name for the DIA Mapping queue in Rabbit MQ
        /// </summary>
        public const string DIAMappingQueue = "dia-mapping-queue";

        /// <summary>
        /// Represents the name for the Managed Starlink queue in Rabbit MQ
        /// </summary>
        public const string ManagedStarlinkQueue = "managed-starlink-queue";
    }
}
