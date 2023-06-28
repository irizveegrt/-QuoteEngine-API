using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The MessageAccepted class represents an event that occurs when a message is accepted.
    /// </summary>
    public class MessageAccepted
    {
        /// <summary>
        /// Gets the Id property. This property represents the unique identifier of the message.
        /// </summary>
        /// <returns>
        /// The unique identifier of the message.
        /// </returns>
        public Guid Id { get; private set; }

        /// <summary>
        /// Gets or sets the Accepted property. This property indicates whether the message has been accepted or not.
        /// </summary>
        /// <returns>
        /// A boolean value indicating whether the message has been accepted or not.
        /// </returns>
        public bool Accepted { get; set; }
    }
}