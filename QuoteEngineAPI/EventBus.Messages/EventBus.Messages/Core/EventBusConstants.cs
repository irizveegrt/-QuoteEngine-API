using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Core
{
	public static class EventBusConstants
	{
		public const string AddressQueue = "address-queue";

		public const string ServiceDIAQueue = "dia-queue";

		public const string ServiceDIAHPQueue = "dia-queue-high-priority";

		public const string AddressResponseQueue = "address-queue-response";

		public const string ServiceResponseDIAQueue = "dia-queue-response";

		public const string ServiceBBQueue = "bb-queue";

		public const string ServiceBBHPQueue = "bb-queue-high-priority";

		public const string ServiceResponseBBQueue = "bb-queue-response";

        public const string ServicePOTSQueue = "POTS-queue";

        public const string ServiceResponsePOTSQueue = "POTS-queue-response";

        //Other queue and response queues
        public const string ServiceResponseQueue = "Consolidated-queue-response";

        public const string ServiceEqupimentQueue = "equ-queue";

		public const string ServiceGridQueue = "grid-queue";

		public const string ServiceVoipQueue = "VOIP-queue";

        public const string ServiceMobilityQueue = "Mobility-queue";

        public const string ServiceVOCQueue = "voc-queue";


        //Resumability Queue

        public const string ResumableQueue = "resumable-queue";

		public const string ResumableResponseQueue = "resumable-response-queue";

		public const string DIAResumableQueue = "dia-resumable-queue";

        public const string EdgeBootQueue = "edge-boot-queue";
    }
}
