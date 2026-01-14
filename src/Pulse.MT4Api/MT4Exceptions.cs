using System;

namespace Pulse.MT4Api
{
    /// <summary>
    /// Base exception for MT4 API errors
    /// </summary>
    public class MT4Exception : Exception
    {
        public int ErrorCode { get; }
        
        public MT4Exception(string message) : base(message)
        {
        }
        
        public MT4Exception(string message, int errorCode) : base(message)
        {
            ErrorCode = errorCode;
        }
        
        public MT4Exception(string message, Exception innerException) 
            : base(message, innerException)
        {
        }
    }
    
    /// <summary>
    /// Exception thrown when MT4 connection fails
    /// </summary>
    public class MT4ConnectionException : MT4Exception
    {
        public MT4ConnectionException(string message) : base(message)
        {
        }
        
        public MT4ConnectionException(string message, int errorCode) 
            : base(message, errorCode)
        {
        }
    }
    
    /// <summary>
    /// Exception thrown when MT4 authentication fails
    /// </summary>
    public class MT4AuthenticationException : MT4Exception
    {
        public MT4AuthenticationException(string message) : base(message)
        {
        }
        
        public MT4AuthenticationException(string message, int errorCode) 
            : base(message, errorCode)
        {
        }
    }
}

