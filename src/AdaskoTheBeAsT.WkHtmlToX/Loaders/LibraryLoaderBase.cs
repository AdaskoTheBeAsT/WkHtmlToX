using System;
using System.IO;
using System.Runtime.InteropServices;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Abstractions;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;

namespace AdaskoTheBeAsT.WkHtmlToX.Loaders;

#pragma warning disable IDISP025 // Class with no virtual dispose method should be sealed.
internal abstract class LibraryLoaderBase
    : ILibraryLoader
{
    internal string? ExplicitPath { get; set; }

    public abstract void Load();

    public abstract void Release();

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    internal static string GetProcessorArchitecture(Architecture architecture)
    {
        return architecture switch
        {
            Architecture.X64 => "x64",
            Architecture.X86 => "x86",
            _ => throw new PlatformNotSupportedException("Only x64 and x86 native renderer processes are supported."),
        };
    }

    protected static string GetCurrentDir() => AppContext.BaseDirectory;

    protected static string GetProcessorArchitecture() => GetProcessorArchitecture(RuntimeInformation.ProcessArchitecture);

    protected string ResolveLibraryPath(
        string runtimeIdentifier,
        string fallbackRuntimeIdentifier,
        string libraryName)
    {
        var resolvedPath = NativeLibraryPathResolver.Resolve(
            libraryName,
            new NativeLibraryPathResolutionOptions
            {
                BaseDirectory = GetCurrentDir(),
                ConfiguredPath = ExplicitPath,
                RuntimeIdentifier = runtimeIdentifier,
                FallbackRuntimeIdentifier = fallbackRuntimeIdentifier,
            });

#pragma warning disable SCS0018 // Path comes from trusted configuration or application base directory probing.
        if (!Path.IsPathRooted(resolvedPath) || !File.Exists(resolvedPath))
#pragma warning restore SCS0018
        {
            throw new DllNotLoadedException();
        }

        return resolvedPath;
    }

    protected abstract void Dispose(bool disposing);
}
#pragma warning restore IDISP025 // Class with no virtual dispose method should be sealed.
