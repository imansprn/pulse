#if WINDOWS
using System;
using Microsoft.Win32.SafeHandles;

namespace Pulse.MT4Api
{
    /// <summary>
    /// SafeHandle wrapper for MT4 Manager API handle
    /// Ensures proper cleanup of unmanaged resources
    /// </summary>
    public class MT4ManagerHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        private MT4ManagerHandle() : base(true) { }
        
        public MT4ManagerHandle(IntPtr handle) : base(true)
        {
            SetHandle(handle);
        }
        
        protected override bool ReleaseHandle()
        {
            if (!IsInvalid)
            {
                try
                {
                    MT4ManagerAPI.CManagerInterface_Release(handle);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
            return true;
        }
    }
}
#endif

