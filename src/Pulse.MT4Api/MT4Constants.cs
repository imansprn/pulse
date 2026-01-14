namespace Pulse.MT4Api
{
    /// <summary>
    /// MT4 Manager API constants
    /// </summary>
    public static class MT4Constants
    {
        // API Version
        public const int ManAPIProgramVersion = 0x0001;
        public const int ManAPIProgramBuild = 0x0001;
        
        // Return codes
        public static class ReturnCodes
        {
            public const int RET_OK = 0;
            public const int RET_ERROR = -1;
            public const int RET_NO_CONNECT = -2;
            public const int RET_NO_DATA = -3;
        }
        
        // Pump event codes
        public static class PumpEvents
        {
            public const int PUMP_START_PUMPING = 0;
            public const int PUMP_STOP_PUMPING = 1;
            public const int PUMP_UPDATE_BIDASK = 2;
            public const int PUMP_UPDATE_TRADES = 3;
            public const int PUMP_UPDATE_USERS = 4;
            public const int PUMP_UPDATE_GROUPS = 5;
            public const int PUMP_UPDATE_SYMBOLS = 6;
            public const int PUMP_UPDATE_ONLINE = 7;
            public const int PUMP_UPDATE_NEWS = 8;
            public const int PUMP_UPDATE_MAIL = 9;
        }
        
        // Transaction types
        public static class TransactionTypes
        {
            public const int TRANS_ADD = 0;
            public const int TRANS_UPDATE = 1;
            public const int TRANS_DELETE = 2;
        }
        
        // Client flags
        public static class ClientFlags
        {
            public const int CLIENT_FLAGS_HIDENEWS = 0x01;
            public const int CLIENT_FLAGS_HIDEMAIL = 0x02;
        }
        
        // Trade commands
        public static class TradeCommands
        {
            public const int OP_BUY = 0;
            public const int OP_SELL = 1;
            public const int OP_BUY_LIMIT = 2;
            public const int OP_SELL_LIMIT = 3;
            public const int OP_BUY_STOP = 4;
            public const int OP_SELL_STOP = 5;
        }
        
        // Trade states
        public static class TradeStates
        {
            public const int TS_OPENED = 0;
            public const int TS_CLOSED = 1;
            public const int TS_DELETED = 2;
        }
    }
}

