using System;
using System.Threading;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Native;

namespace AdaskoTheBeAsT.WkHtmlToX.Loaders;

internal static class NativeLibraryBinding
{
    private static readonly ProcessPinnedLibrary<IWkHtmlToXNativeApi> PinnedLibrary = new();
    private static IWkHtmlToXNativeApi? _api;

    internal static IWkHtmlToXNativeApi Api =>
        Volatile.Read(ref _api)
        ?? PinnedLibrary.Binding
        ?? throw new InvalidOperationException("Load the native library before invoking it.");

    internal static IWkHtmlToXNativeApi Load(string path, bool isWindows)
    {
        var api = PinnedLibrary.GetOrLoad(
            path,
            CreateBindingFactory(isWindows));
        Volatile.Write(ref _api, api);
        return api;
    }

    internal static Func<UnmanagedLibrary, IWkHtmlToXNativeApi> CreateBindingFactory(bool isWindows) =>
        isWindows
            ? static library => new WkHtmlToXWindowsNativeApi(library)
            : static library => new WkHtmlToXPosixNativeApi(library);
}
