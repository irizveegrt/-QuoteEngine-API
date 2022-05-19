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

		public const string AddressResponseQueue = "address-queue-response";

		public const string ServiceResponseDIAQueue = "dia-queue-response";

		public const string ServiceBBQueue = "bb-queue";

		public const string ServiceResponseBBQueue = "bb-queue-response";

		//todo public const string ServiceEqupimentQueue = "equ-queue";
	}
}
