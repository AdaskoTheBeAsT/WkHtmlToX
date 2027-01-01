using System;
using System.ComponentModel;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;

namespace AdaskoTheBeAsT.WkHtmlToX.Loaders;

internal sealed class LibraryLoaderWindows
    : LibraryLoaderBase
{
    private const string LibraryName = "wkhtmltox.dll";

    public override void Load()
    {
        // https://docs.microsoft.com/en-us/dotnet/core/rid-catalog
        var runtimeIdentifier = $"win-{GetProcessorArchitecture()}";
        var path = ResolveLibraryPath(runtimeIdentifier, runtimeIdentifier, LibraryName);

        try
        {
            _ = NativeLibraryBinding.Load(path, isWindows: true);
        }
        catch (Win32Exception ex)
        {
            throw new DllNotLoadedException($"LoadLibrary failed: {path}", ex);
        }
        catch (DllNotFoundException ex)
        {
            throw new DllNotLoadedException($"LoadLibrary failed: {path}", ex);
        }
    }

    public override void Release()
    {
        // Native code remains bound for the process lifetime; sessions still terminate.
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Release();
        }
    }
}
