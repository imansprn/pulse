using System.Runtime.InteropServices;

namespace Pulse.MT4Api
{
    /// <summary>
    /// Marshaled structures matching MT4ManagerAPI.h
    /// </summary>
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct TradeRecord
    {
        public int order;              // Order ticket
        public int login;              // User login
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 12)]
        public string symbol;          // Symbol
        public int digits;             // Symbol digits
        public int cmd;                // Trade command
        public int volume;             // Volume in lots
        public int open_time;          // Open time
        public double open_price;      // Open price
        public double sl;               // Stop loss
        public double tp;               // Take profit
        public int close_time;         // Close time
        public double close_price;     // Close price
        public double commission;       // Commission
        public double commission_agent; // Agent commission
        public double swaps;            // Swaps
        public double profit;           // Profit
        public double taxes;            // Taxes
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string comment;         // Comment
        public int expiration;         // Expiration time
        public int reason;             // Reason
        public int gw_volume;          // Gateway volume
        public int gw_order;          // Gateway order
        public int gw_open_price;     // Gateway open price
        public int gw_close_price;    // Gateway close price
        public double margin_rate;     // Margin rate
        public int timestamp;         // Timestamp
        public int activation;        // Activation
        public int state;             // Trade state
        public int magic;             // Magic number
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct SymbolInfo
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 12)]
        public string symbol;          // Symbol name
        public int digits;             // Symbol digits
        public int count;              // Count
        public double bid;              // Bid price
        public double ask;              // Ask price
        public int lasttime;           // Last update time
        public double point;            // Point size
        public int spread;              // Spread
        public double high;             // High price
        public double low;              // Low price
        public double commission;       // Commission
        public int comm_type;          // Commission type
        public int spread_balance;      // Spread balance
        public int update_flag;        // Update flag
        public int visible;            // Visible flag
        public int xtype;              // Symbol type
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct UserRecord
    {
        public int login;              // Login
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string group;           // Group
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string name;            // Name
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string password;        // Password
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string phone;            // Phone
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string email;           // Email
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string address;         // Address
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string city;            // City
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string state;           // State
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string zipcode;         // Zipcode
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string country;         // Country
        public int leverage;            // Leverage
        public int enable;             // Enable flag
        public int enable_change_password; // Enable change password
        public int enable_read_only;   // Enable read only
        public double balance;          // Balance
        public double credit;           // Credit
        public double prev_balance;     // Previous balance
        public double prev_equity;      // Previous equity
        public double prev_month_balance; // Previous month balance
        public double prev_month_equity;  // Previous month equity
        public int regdate;            // Registration date
        public int lastdate;           // Last date
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string last_ip;         // Last IP
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string comment;         // Comment
        public int status;             // Status
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct OnlineRecord
    {
        public int login;              // Login
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string group;           // Group
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string ip;              // IP address
        public int enable;             // Enable flag
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct ConSymbol
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 12)]
        public string symbol;          // Symbol name
        public int digits;             // Digits
        public double point;            // Point
        public int spread;              // Spread
        public double commission;       // Commission
        public int comm_type;          // Commission type
        public int count;              // Count
        public double high;             // High
        public double low;             // Low
        public int spread_balance;      // Spread balance
        public int update_flag;        // Update flag
        public int visible;            // Visible
        public int xtype;              // Type
        public int realtime;           // Realtime flag
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    public struct ConGroup
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string group;           // Group name
        public int enable;             // Enable flag
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string description;     // Description
    }
    
    /// <summary>
    /// MT4 C++ vector structure for marshaling collections
    /// MT4 uses std::vector which has this memory layout
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MT4Vector
    {
        public IntPtr data;      // Pointer to first element
        public IntPtr end;       // Pointer past last element  
        public IntPtr capacity;  // Pointer to end of allocated storage
        
        /// <summary>
        /// Calculate number of elements in vector
        /// </summary>
        public int Count(int elementSize)
        {
            if (data == IntPtr.Zero || end == IntPtr.Zero)
                return 0;
            
            long byteCount = end.ToInt64() - data.ToInt64();
            if (byteCount < 0 || elementSize <= 0)
                return 0;
            
            return (int)(byteCount / elementSize);
        }
    }
}

