namespace Pulse.MT4Manager.Wrapper.Exceptions
{
    /// <summary>
    /// Exception thrown when MT4 connection operations fail
    /// </summary>
    public class MT4ConnectionException : MT4WrapperException
    {
        /// <summary>
        /// Initializes a new instance of MT4ConnectionException
        /// </summary>
        public MT4ConnectionException()
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4ConnectionException with a message
        /// </summary>
        /// <param name="message">Error message</param>
        public MT4ConnectionException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4ConnectionException with a message and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="innerException">Inner exception</param>
        public MT4ConnectionException(string message, System.Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4ConnectionException with a message and error code
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        public MT4ConnectionException(string message, int errorCode) : base(message, errorCode)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4ConnectionException with a message, error code, and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        /// <param name="innerException">Inner exception</param>
        public MT4ConnectionException(string message, int errorCode, System.Exception innerException) : base(message, errorCode, innerException)
        {
        }
    }
}
