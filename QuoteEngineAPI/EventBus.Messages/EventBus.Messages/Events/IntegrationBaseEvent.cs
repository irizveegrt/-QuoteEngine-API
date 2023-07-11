using System;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The IntegrationBaseEvent class is a base class for all integration events. 
    /// It contains properties common to all integration events such as Id and CreationDate.
    /// </summary>
    public class IntegrationBaseEvent
    {
        /// <summary>
        /// Default constructor for the IntegrationBaseEvent class. 
        /// It initializes a new instance of the IntegrationBaseEvent class with a new Guid for the Id and the current UTC date and time for the CreationDate.
        /// </summary>
        public IntegrationBaseEvent()
        {
            Id = Guid.NewGuid();
            CreationDate = DateTime.UtcNow;
        }

        /// <summary>
        /// Overloaded constructor for the IntegrationBaseEvent class. 
        /// It initializes a new instance of the IntegrationBaseEvent class with the provided Guid for the Id and the provided date and time for the CreationDate.
        /// </summary>
        /// <param name="id">The unique identifier for the event.</param>
        /// <param name="createDate">The date and time the event was created.</param>
        public IntegrationBaseEvent(Guid id, DateTime createDate)
        {
            Id = id;
            CreationDate = createDate;
        }

        /// <summary>
        /// Gets the Id property. This property represents the unique identifier of the event.
        /// </summary>
        /// <returns>
        /// The unique identifier of the event.
        /// </returns>
        public Guid Id { get; private set; }

        /// <summary>
        /// Gets the CreationDate property. This property represents the date and time the event was created.
        /// </summary>
        /// <returns>
        /// The date and time the event was created.
        /// </returns>
        public DateTime CreationDate { get; private set; }
    }
}