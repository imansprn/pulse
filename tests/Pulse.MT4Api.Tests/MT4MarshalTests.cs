using System;
using Xunit;
using Pulse.MT4Api;
using Pulse.Core;

namespace Pulse.MT4Api.Tests
{
    public class MT4MarshalTests
    {
        [Fact]
        public void MarshalTradeRecord_WithNullPointer_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => MT4Marshal.MarshalTradeRecord(IntPtr.Zero));
        }
        
        // Add more tests as needed
    }
}

