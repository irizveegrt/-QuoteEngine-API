using System;
using System.Runtime.Serialization;

namespace DomainQE.Repositories
{
    /// <summary>
    /// The ValidationException class is a custom exception class that extends the base Exception class. 
    /// It is used to throw exceptions specifically related to validation errors in the DomainQE.Repositories namespace.
    /// </summary>
    /// <remarks>
    /// This class is marked with the Serializable attribute, which allows it to be serialized and deserialized, 
    /// making it possible to save and load instances of this class.
    /// </remarks>
    [Serializable]
    public class ValidationException : Exception
    {
        /// <summary>
        /// Default constructor for the ValidationException class. Initializes a new instance of the ValidationException class.
        /// </summary>
        public ValidationException() : base() { }

        /// <summary>
        /// Overloaded constructor for the ValidationException class. Initializes a new instance of the ValidationException class with a specified error message.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        public ValidationException(string message) : base(message) { }

        /// <summary>
        /// Overloaded constructor for the ValidationException class. Initializes a new instance of the ValidationException class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception. If the innerException parameter is not a null reference, the current exception is raised in a catch block that handles the inner exception.</param>
        public ValidationException(string message, Exception inner) : base(message, inner) { }

        /// <summary>
        /// Protected constructor for the ValidationException class. Initializes a new instance of the ValidationException class with serialized data.
        /// </summary>
        /// <param name="info">The System.Runtime.Serialization.SerializationInfo that holds the serialized object data about the exception being thrown.</param>
        /// <param name="context">The System.Runtime.Serialization.StreamingContext that contains contextual information about the source or destination.</param>
        protected ValidationException(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }
    }
}