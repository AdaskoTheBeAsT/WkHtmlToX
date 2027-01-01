#if NETFRAMEWORK
using System;
using System.Runtime.InteropServices;
using System.Security;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

[SuppressUnmanagedCodeSecurity]
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void RawStringCallback(IntPtr converter, IntPtr messagePointer);
#endif
