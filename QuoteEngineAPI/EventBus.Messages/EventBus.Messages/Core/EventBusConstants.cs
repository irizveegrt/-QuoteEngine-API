using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Core
{
	public static class EventBusConstants
	{
		public const string AddressQueue = "chai-local-queue";

		public const string ServiceDIAQueue = "chai-local2-queue";

		public const string ServiceDIAHPQueue = "chai-local2-queue-high-priority";

		public const string AddressResponseQueue = "chai-local-queue-response";

		public const string ServiceResponseDIAQueue = "chai-local2-queue-response";

		public const string ServiceBBQueue = "chai-local3-queue";

		public const string ServiceBBHPQueue = "chai-local3-queue-high-priority";

		public const string ServiceResponseBBQueue = "chai-local3-queue-response";

		public const string ServiceEqupimentQueue = "chai-local4-queue";

		public const string ServiceGridQueue = "chai-local5-queue";

		public const string ResumableQueue = "resumable-queue";

		public const string ResumableResponseQueue = "resumable-response-queue";

		public const string DIAResumableQueue = "dia-resumable-queue";

		//POTS Queue

		public const string ServicePOTSQueue = "chai-local6-queue";

		public const string ServiceResponsePOTSQueue = "chai-local6-queue-response";
	}
}
