using System;

namespace Pulse.MT4Manager.Wrapper.Exceptions
{
    /// <summary>
    /// Base exception for all MT4 Manager Wrapper errors
    /// </summary>
    public class MT4WrapperException : Exception
    {
        /// <summary>
        /// Error code from MT4 (if available)
        /// </summary>
        public int? ErrorCode { get; }

        /// <summary>
        /// Initializes a new instance of MT4WrapperException
        /// </summary>
        public MT4WrapperException()
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4WrapperException with a message
        /// </summary>
        /// <param name="message">Error message</param>
        public MT4WrapperException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4WrapperException with a message and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="innerException">Inner exception</param>
        public MT4WrapperException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// Initializes a new instance of MT4WrapperException with a message and error code
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        public MT4WrapperException(string message, int errorCode) : base(message)
        {
            ErrorCode = errorCode;
        }

        /// <summary>
        /// Initializes a new instance of MT4WrapperException with a message, error code, and inner exception
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="errorCode">MT4 error code</param>
        /// <param name="innerException">Inner exception</param>
        public MT4WrapperException(string message, int errorCode, Exception innerException) : base(message, innerException)
        {
            ErrorCode = errorCode;
        }
    }
}
