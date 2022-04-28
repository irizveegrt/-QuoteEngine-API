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
	}
}
