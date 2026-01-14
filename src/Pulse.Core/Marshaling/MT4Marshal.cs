using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

using Pulse.MT4Api;
using Pulse.Abstractions.Models;

namespace Pulse.Core
{
    /// <summary>
    /// Helper class for marshaling MT4 structures
    /// </summary>
    public static class MT4Marshal
    {
        private static ILogger? _logger;
        
        /// <summary>
        /// Set logger for marshaling operations
        /// </summary>
        public static void SetLogger(ILogger logger)
        {
            _logger = logger;
        }
        
        /// <summary>
        /// Marshal TradeRecord from unmanaged pointer
        /// </summary>
        public static Trade MarshalTradeRecord(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
            {
                _logger?.LogWarning("Null pointer passed to MarshalTradeRecord");
                throw new ArgumentNullException(nameof(ptr), "Cannot marshal null pointer");
            }
            
            try
            {
                var record = Marshal.PtrToStructure<TradeRecord>(ptr);
                
                // Validate critical fields
                if (record.order <= 0)
                {
                    throw new InvalidDataException($"Invalid trade order: {record.order}");
                }
            
                return new Trade
                {
                    Order = record.order,
                    Login = record.login,
                    Symbol = record.symbol?.TrimEnd('\0') ?? string.Empty,
                    Digits = record.digits,
                    Cmd = record.cmd,
                    Volume = record.volume,
                    OpenTime = DateTimeOffset.FromUnixTimeSeconds(record.open_time).DateTime,
                    OpenPrice = record.open_price,
                    StopLoss = record.sl,
                    TakeProfit = record.tp,
                    CloseTime = record.close_time > 0 
                        ? DateTimeOffset.FromUnixTimeSeconds(record.close_time).DateTime 
                        : (DateTime?)null,
                    ClosePrice = record.close_price,
                    Commission = record.commission,
                    CommissionAgent = record.commission_agent,
                    Swap = record.swaps,
                    Profit = record.profit,
                    Taxes = record.taxes,
                    Comment = record.comment?.TrimEnd('\0') ?? string.Empty,
                    Expiration = record.expiration > 0 
                        ? DateTimeOffset.FromUnixTimeSeconds(record.expiration).DateTime 
                        : (DateTime?)null,
                    Reason = record.reason,
                    GwVolume = record.gw_volume,
                    GwOrder = record.gw_order,
                    GwOpenPrice = record.gw_open_price,
                    GwClosePrice = record.gw_close_price,
                    MarginRate = record.margin_rate,
                    State = record.state,
                    Magic = record.magic,
                    Activation = record.activation
                };
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error marshaling trade record");
                throw;
            }
        }
        
        /// <summary>
        /// Marshal SymbolInfo from unmanaged pointer
        /// </summary>
        public static Quote MarshalSymbolInfo(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                throw new ArgumentNullException(nameof(ptr));
            
            var info = Marshal.PtrToStructure<SymbolInfo>(ptr);
            
            return new Quote
            {
                Symbol = info.symbol?.TrimEnd('\0') ?? string.Empty,
                Digits = info.digits,
                Bid = info.bid,
                Ask = info.ask,
                LastTime = DateTimeOffset.FromUnixTimeSeconds(info.lasttime).DateTime,
                Point = info.point,
                Spread = info.spread,
                High = info.high,
                Low = info.low,
                Commission = info.commission,
                CommissionType = info.comm_type
            };
        }
        
        /// <summary>
        /// Marshal UserRecord from unmanaged pointer
        /// </summary>
        public static User MarshalUserRecord(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                throw new ArgumentNullException(nameof(ptr));
            
            var record = Marshal.PtrToStructure<UserRecord>(ptr);
            
            return new User
            {
                Login = record.login,
                Group = record.group?.TrimEnd('\0') ?? string.Empty,
                Name = record.name?.TrimEnd('\0') ?? string.Empty,
                Phone = record.phone?.TrimEnd('\0') ?? string.Empty,
                Email = record.email?.TrimEnd('\0') ?? string.Empty,
                Address = record.address?.TrimEnd('\0') ?? string.Empty,
                City = record.city?.TrimEnd('\0') ?? string.Empty,
                State = record.state?.TrimEnd('\0') ?? string.Empty,
                Zipcode = record.zipcode?.TrimEnd('\0') ?? string.Empty,
                Country = record.country?.TrimEnd('\0') ?? string.Empty,
                Leverage = record.leverage,
                Enable = record.enable != 0,
                EnableChangePassword = record.enable_change_password != 0,
                EnableReadOnly = record.enable_read_only != 0,
                Balance = record.balance,
                Credit = record.credit,
                PreviousBalance = record.prev_balance,
                PreviousEquity = record.prev_equity,
                PreviousMonthBalance = record.prev_month_balance,
                PreviousMonthEquity = record.prev_month_equity,
                RegistrationDate = DateTimeOffset.FromUnixTimeSeconds(record.regdate).DateTime,
                LastDate = DateTimeOffset.FromUnixTimeSeconds(record.lastdate).DateTime,
                LastIp = record.last_ip?.TrimEnd('\0') ?? string.Empty,
                Comment = record.comment?.TrimEnd('\0') ?? string.Empty,
                Status = record.status
            };
        }
        
        /// <summary>
        /// Marshal OnlineRecord from unmanaged pointer
        /// </summary>
        public static OnlineUser MarshalOnlineRecord(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                throw new ArgumentNullException(nameof(ptr));
            
            var record = Marshal.PtrToStructure<OnlineRecord>(ptr);
            
            return new OnlineUser
            {
                Login = record.login,
                Group = record.group?.TrimEnd('\0') ?? string.Empty,
                Ip = record.ip?.TrimEnd('\0') ?? string.Empty,
                Enable = record.enable != 0
            };
        }
        
        /// <summary>
        /// Marshal ConSymbol from unmanaged pointer
        /// </summary>
        public static Symbol MarshalConSymbol(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                throw new ArgumentNullException(nameof(ptr));
            
            var symbol = Marshal.PtrToStructure<ConSymbol>(ptr);
            
            return new Symbol
            {
                Name = symbol.symbol?.TrimEnd('\0') ?? string.Empty,
                Digits = symbol.digits,
                Point = symbol.point,
                Spread = symbol.spread,
                Commission = symbol.commission,
                CommissionType = symbol.comm_type,
                Count = symbol.count,
                High = symbol.high,
                Low = symbol.low,
                SpreadBalance = symbol.spread_balance,
                UpdateFlag = symbol.update_flag,
                Visible = symbol.visible != 0,
                Type = symbol.xtype,
                Realtime = symbol.realtime != 0
            };
        }
        
        // ========== Vector Marshaling Methods ==========
        // MT4 returns collections as C++ std::vector which has this memory layout
        
        /// <summary>
        /// Marshal MT4 vector of ConGroup structures
        /// </summary>
        public static Group[] MarshalGroupVector(IntPtr vectorPtr)
        {
            if (vectorPtr == IntPtr.Zero)
                return Array.Empty<Group>();
            
            var vector = Marshal.PtrToStructure<MT4Vector>(vectorPtr);
            int elementSize = Marshal.SizeOf<ConGroup>();
            int count = vector.Count(elementSize);
            
            if (count == 0)
                return Array.Empty<Group>();
            
            var groups = new Group[count];
            for (int i = 0; i < count; i++)
            {
                var elementPtr = IntPtr.Add(vector.data, i * elementSize);
                var conGroup = Marshal.PtrToStructure<ConGroup>(elementPtr);
                groups[i] = new Group
                {
                    Name = conGroup.group?.TrimEnd('\0') ?? string.Empty,
                    Enable = conGroup.enable != 0,
                    Description = conGroup.description?.TrimEnd('\0') ?? string.Empty
                };
            }
            
            return groups;
        }
        
        /// <summary>
        /// Marshal MT4 vector of ConSymbol structures
        /// </summary>
        public static Symbol[] MarshalSymbolVector(IntPtr vectorPtr)
        {
            if (vectorPtr == IntPtr.Zero)
                return Array.Empty<Symbol>();
            
            var vector = Marshal.PtrToStructure<MT4Vector>(vectorPtr);
            int elementSize = Marshal.SizeOf<ConSymbol>();
            int count = vector.Count(elementSize);
            
            if (count == 0)
                return Array.Empty<Symbol>();
            
            var symbols = new Symbol[count];
            for (int i = 0; i < count; i++)
            {
                var elementPtr = IntPtr.Add(vector.data, i * elementSize);
                symbols[i] = MarshalConSymbol(elementPtr);
            }
            
            return symbols;
        }
        
        /// <summary>
        /// Marshal MT4 vector of TradeRecord structures
        /// </summary>
        public static Trade[] MarshalTradeVector(IntPtr vectorPtr)
        {
            if (vectorPtr == IntPtr.Zero)
                return Array.Empty<Trade>();
            
            var vector = Marshal.PtrToStructure<MT4Vector>(vectorPtr);
            int elementSize = Marshal.SizeOf<TradeRecord>();
            int count = vector.Count(elementSize);
            
            // Add bounds check to prevent excessive allocations
            const int MAX_ELEMENTS = 100000;
            if (count < 0 || count > MAX_ELEMENTS)
            {
                _logger?.LogError("Invalid vector count: {Count}", count);
                return Array.Empty<Trade>();
            }
            
            if (count == 0)
                return Array.Empty<Trade>();
            
            var trades = new Trade[count];
            for (int i = 0; i < count; i++)
            {
                var elementPtr = IntPtr.Add(vector.data, i * elementSize);
                trades[i] = MarshalTradeRecord(elementPtr);
            }
            
            return trades;
        }
        
        /// <summary>
        /// Marshal MT4 vector of UserRecord structures
        /// </summary>
        public static User[] MarshalUserVector(IntPtr vectorPtr)
        {
            if (vectorPtr == IntPtr.Zero)
                return Array.Empty<User>();
            
            var vector = Marshal.PtrToStructure<MT4Vector>(vectorPtr);
            int elementSize = Marshal.SizeOf<UserRecord>();
            int count = vector.Count(elementSize);
            
            // Add bounds check
            const int MAX_ELEMENTS = 100000;
            if (count < 0 || count > MAX_ELEMENTS)
            {
                _logger?.LogError("Invalid vector count: {Count}", count);
                return Array.Empty<User>();
            }
            
            if (count == 0)
                return Array.Empty<User>();
            
            var users = new User[count];
            for (int i = 0; i < count; i++)
            {
                var elementPtr = IntPtr.Add(vector.data, i * elementSize);
                users[i] = MarshalUserRecord(elementPtr);
            }
            
            return users;
        }
        
        /// <summary>
        /// Marshal MT4 vector of SymbolInfo structures (for GetSymbolInfoUpdated)
        /// </summary>
        public static Quote[] MarshalSymbolInfoVector(IntPtr vectorPtr)
        {
            if (vectorPtr == IntPtr.Zero)
                return Array.Empty<Quote>();
            
            var vector = Marshal.PtrToStructure<MT4Vector>(vectorPtr);
            int elementSize = Marshal.SizeOf<SymbolInfo>();
            int count = vector.Count(elementSize);
            
            // Add bounds check
            const int MAX_ELEMENTS = 10000;
            if (count < 0 || count > MAX_ELEMENTS)
            {
                _logger?.LogError("Invalid vector count: {Count}", count);
                return Array.Empty<Quote>();
            }
            
            if (count == 0)
                return Array.Empty<Quote>();
            
            var quotes = new Quote[count];
            for (int i = 0; i < count; i++)
            {
                var elementPtr = IntPtr.Add(vector.data, i * elementSize);
                quotes[i] = MarshalSymbolInfo(elementPtr);
            }
            
            return quotes;
        }
    }
}

