#if WINDOWS
using System;
using System.Runtime.InteropServices;

namespace Pulse.MT4Api
{
    /// <summary>
    /// Direct P/Invoke declarations for MT4 Manager API DLL
    /// Uses mtmanapi64.dll (x64 only)
    /// Windows-only - use MT4ManagerMock on other platforms
    /// </summary>
    public static class MT4ManagerAPI
    {
        // MT4 Manager API DLL - x64 only
        // This project is configured for x64 platform only
        private const string DllName = "mtmanapi64.dll";
        
        // Callback delegate for pump events
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        public delegate void PumpCallback(int code, int typ, IntPtr data, IntPtr param);
        
        // Factory methods
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int ManagerFactory_Init();
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr ManagerFactory_Create(int apiVersion);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int ManagerFactory_IsValid(IntPtr factory);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int ManagerFactory_WinsockStartup(IntPtr factory);
        
        // Connection management
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CManagerInterface_Connect(
            IntPtr manager,
            [MarshalAs(UnmanagedType.LPStr)] string server);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CManagerInterface_Login(
            IntPtr manager,
            int account,
            [MarshalAs(UnmanagedType.LPStr)] string password);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CManagerInterface_Disconnect(IntPtr manager);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CManagerInterface_IsConnected(IntPtr manager);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CManagerInterface_Ping(IntPtr manager);
        
        // Pumping mechanism
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CManagerInterface_PumpingSwitchEx(
            IntPtr manager,
            PumpCallback callback,
            int flags,
            IntPtr param);
        
        // Resource cleanup
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CManagerInterface_Release(IntPtr manager);
        
        // Error handling
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_ErrorDescription(
            IntPtr manager,
            int code);
        
        // Symbol operations
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_SymbolsGetAll(IntPtr manager);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_SymbolInfoUpdated(
            IntPtr manager,
            int maxSymbols);
        
        // Trade operations
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_TradesGet(IntPtr manager);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_TradeGet(IntPtr manager, int order);
        
        // User operations
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_UsersGet(IntPtr manager);
        
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_UserGet(IntPtr manager, int login);
        
        // Online users
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_OnlineGet(IntPtr manager);
        
        // Group operations
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CManagerInterface_GroupsGet(IntPtr manager);
        
        // Helper methods
        public static int MakeApiVersion()
        {
            return (MT4Constants.ManAPIProgramBuild << 16) | MT4Constants.ManAPIProgramVersion;
        }
        
        public static string GetErrorDescription(IntPtr manager, int errorCode)
        {
            var ptr = CManagerInterface_ErrorDescription(manager, errorCode);
            if (ptr == IntPtr.Zero)
                return "Unknown error";
            
            return Marshal.PtrToStringAnsi(ptr) ?? "Unknown error";
        }
    }
}
#endif

