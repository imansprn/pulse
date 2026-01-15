namespace Pulse.MT4Manager.Wrapper.Exceptions
{
    /// <summary>
    /// Exception thrown when MT4 authentication/login operations fail
    /// </summary>
    public class MT4AuthenticationException : MT4WrapperException
    {
        /// <summary>
        /// Initializes a new instance of MT4AuthenticationException
        /// </summary>
        public MT4AuthenticationException()
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4AuthenticationException with a message
        /// </summary>
        /// <param name="message">Error message</param>
        public MT4AuthenticationException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4AuthenticationException with a message and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="innerException">Inner exception</param>
        public MT4AuthenticationException(string message, System.Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4AuthenticationException with a message and error code
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        public MT4AuthenticationException(string message, int errorCode) : base(message, errorCode)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4AuthenticationException with a message, error code, and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        /// <param name="innerException">Inner exception</param>
        public MT4AuthenticationException(string message, int errorCode, System.Exception innerException) : base(message, errorCode, innerException)
        {
        }
    }
}
