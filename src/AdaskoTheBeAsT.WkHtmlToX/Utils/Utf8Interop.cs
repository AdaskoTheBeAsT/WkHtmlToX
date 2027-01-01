using System;
using AdaskoTheBeAsT.Interop.Unmanaged;

namespace AdaskoTheBeAsT.WkHtmlToX.Utils;

internal static class Utf8Interop
{
    internal static string PtrToString(IntPtr pointer) =>
        NativeUtf8View.FromTrustedNullTerminated(pointer).ToManagedString(throwOnInvalidBytes: false);
}
