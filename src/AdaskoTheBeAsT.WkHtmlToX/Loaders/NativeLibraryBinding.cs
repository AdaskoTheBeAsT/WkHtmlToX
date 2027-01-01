using System;
using System.Threading;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Native;

namespace AdaskoTheBeAsT.WkHtmlToX.Loaders;

internal static class NativeLibraryBinding
{
    private static readonly ProcessPinnedLibrary<WkHtmlToXNativeApi> PinnedLibrary = new();
    private static WkHtmlToXNativeApi? _api;

    internal static WkHtmlToXNativeApi Api =>
        Volatile.Read(ref _api)
        ?? PinnedLibrary.Binding
        ?? throw new InvalidOperationException("Load the native library before invoking it.");

    internal static WkHtmlToXNativeApi Load(string path)
    {
        var api = PinnedLibrary.GetOrLoad(
            path,
            static library => new WkHtmlToXNativeApi(library));
        Volatile.Write(ref _api, api);
        return api;
    }
}
