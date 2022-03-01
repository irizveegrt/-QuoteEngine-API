using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    public class MessageAccepted
    {
        public Guid Id { get; private set; }
        public bool Accepted { get; set; }
    }
}
