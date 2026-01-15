namespace Pulse.MT4Manager.Wrapper.Exceptions
{
    /// <summary>
    /// Exception thrown when MT4 operations fail
    /// </summary>
    public class MT4OperationException : MT4WrapperException
    {
        /// <summary>
        /// Initializes a new instance of MT4OperationException
        /// </summary>
        public MT4OperationException()
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4OperationException with a message
        /// </summary>
        /// <param name="message">Error message</param>
        public MT4OperationException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4OperationException with a message and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="innerException">Inner exception</param>
        public MT4OperationException(string message, System.Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4OperationException with a message and error code
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        public MT4OperationException(string message, int errorCode) : base(message, errorCode)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4OperationException with a message, error code, and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        /// <param name="innerException">Inner exception</param>
        public MT4OperationException(string message, int errorCode, System.Exception innerException) : base(message, errorCode, innerException)
        {
        }
    }
}
