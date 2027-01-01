using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;

namespace AdaskoTheBeAsT.WkHtmlToX.Loaders;

[ExcludeFromCodeCoverage]
internal abstract class LibraryLoaderPosix
    : LibraryLoaderBase
{
    public override void Load()
    {
        _ = GetProcessorArchitecture();
        var libraryName = GetLibraryName();
        var runtimeIdentifier = ExplicitPath is null ? GetRuntimeIdentifier() : string.Empty;
        var fallbackRuntimeIdentifier = ExplicitPath is null ? GetFallbackRuntimeIdentifier() : string.Empty;
        var path = ResolveLibraryPath(runtimeIdentifier, fallbackRuntimeIdentifier, libraryName);

        try
        {
            _ = NativeLibraryBinding.Load(path, isWindows: false);
        }
        catch (Win32Exception ex)
        {
            throw new DllNotLoadedException($"dlopen failed: {path} : {ex.Message}", ex);
        }
        catch (DllNotFoundException ex)
        {
            throw new DllNotLoadedException($"dlopen failed: {path} : {ex.Message}", ex);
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

    protected abstract string GetLibraryName();

    protected abstract string GetRuntimeIdentifier();

    protected virtual string GetFallbackRuntimeIdentifier() => GetRuntimeIdentifier();
}
