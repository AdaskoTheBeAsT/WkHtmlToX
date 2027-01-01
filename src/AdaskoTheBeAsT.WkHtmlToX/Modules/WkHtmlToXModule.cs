using System;
#if NETFRAMEWORK
using System.Buffers;
#endif
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Abstractions;
using AdaskoTheBeAsT.WkHtmlToX.Engine;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;
using AdaskoTheBeAsT.WkHtmlToX.Loaders;
using AdaskoTheBeAsT.WkHtmlToX.Native;
using AdaskoTheBeAsT.WkHtmlToX.Utils;

namespace AdaskoTheBeAsT.WkHtmlToX.Modules;

#pragma warning disable S6640 // Unsafe stackalloc and native memory views are bounded and validated.
[ExcludeFromCodeCoverage]
internal abstract class WkHtmlToXModule
    : IWkHtmlToXModule,
        IWkHtmlToXUnmanagedCallbackModule
{
    protected const int MaxBufferSize = 2048;
#if NETFRAMEWORK
    private const int MaxCopyBufferSize = 81920;
#endif

    protected static IWkHtmlToXNativeApi Api => NativeLibraryBinding.Api;

    public abstract int Initialize(
        int useGraphics);

    public abstract int Terminate();

    public abstract int ExtendedQt();

    public string GetLibraryVersion()
    {
        var ptr = GetLibraryVersionImpl();
        return Utf8Interop.PtrToString(ptr);
    }

    public abstract IntPtr CreateGlobalSettings();

    public abstract void DestroyGlobalSetting(
        IntPtr settings);

    public abstract int SetGlobalSetting(
        IntPtr settings,
        string name,
        string? value);

    public unsafe string GetGlobalSetting(
        IntPtr settings,
        string name)
    {
        var buffer = stackalloc byte[MaxBufferSize];
        var retVal = GetGlobalSettingImpl(
            settings,
            name,
            buffer,
            MaxBufferSize);

        if (retVal != 1)
        {
            throw new GetGlobalSettingsFailedException($"GetGlobalSettings failed for obtaining setting={name}");
        }

        try
        {
            return NativeUtf8View.FromNullTerminated((nint)buffer, MaxBufferSize - 1)
                .ToManagedString(throwOnInvalidBytes: false);
        }
        catch (InvalidDataException ex)
        {
            throw new GetGlobalSettingsFailedException(
                $"GetGlobalSettings failed for obtaining setting={name}. Returned value was not null-terminated.",
                ex);
        }
    }

    public abstract IntPtr CreateConverter(
        IntPtr globalSettings);

    public abstract void DestroyConverter(
        IntPtr converter);

    public void SetWarningCallback(
        IntPtr converter,
        StringCallback callback) =>
        SetWarningCallbackPointer(converter, GetCallbackPointer(callback));

    public void SetErrorCallback(
        IntPtr converter,
        StringCallback callback) =>
        SetErrorCallbackPointer(converter, GetCallbackPointer(callback));

    public void SetPhaseChangedCallback(
        IntPtr converter,
        VoidCallback callback) =>
        SetPhaseChangedCallbackPointer(converter, GetCallbackPointer(callback));

    public void SetProgressChangedCallback(
        IntPtr converter,
        IntCallback callback) =>
        SetProgressChangedCallbackPointer(converter, GetCallbackPointer(callback));

    public void SetFinishedCallback(
        IntPtr converter,
        IntCallback callback) =>
        SetFinishedCallbackPointer(converter, GetCallbackPointer(callback));

    public abstract void SetWarningCallbackPointer(
        IntPtr converter,
        IntPtr callback);

    public abstract void SetErrorCallbackPointer(
        IntPtr converter,
        IntPtr callback);

    public abstract void SetPhaseChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback);

    public abstract void SetProgressChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback);

    public abstract void SetFinishedCallbackPointer(
        IntPtr converter,
        IntPtr callback);

    public abstract bool Convert(
        IntPtr converter);

    public abstract int GetCurrentPhase(
        IntPtr converter);

    public string GetPhaseDescription(
        IntPtr converter,
        int phase)
    {
        var ptr = GetPhaseDescriptionImpl(converter, phase);
        return Utf8Interop.PtrToString(ptr);
    }

    public string GetProgressDescription(
        IntPtr converter)
    {
        var ptr = GetProgressStringImpl(converter);
        return Utf8Interop.PtrToString(ptr);
    }

    public abstract int GetPhaseCount(
        IntPtr converter);

    public abstract int GetHttpErrorCode(
        IntPtr converter);

    public void GetOutput(IntPtr converter, Stream stream)
    {
#if NET
        ArgumentNullException.ThrowIfNull(stream);
#else
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }
#endif
        GetOutput(converter, _ => stream);
    }

    public void GetOutput(
        IntPtr converter,
        Func<int, Stream> createStreamFunc)
    {
#if NET
        ArgumentNullException.ThrowIfNull(createStreamFunc);
#else
        if (createStreamFunc is null)
        {
            throw new ArgumentNullException(nameof(createStreamFunc));
        }
#endif
        var totalLength = GetOutputImpl(converter, out var data);
        if (totalLength < 0 || (totalLength > 0 && data == IntPtr.Zero))
        {
            throw new InvalidOperationException("The native renderer returned an invalid output buffer.");
        }

        NativeMemoryValidation.ValidatePointerAndLength(data, totalLength);

        if (totalLength == 0)
        {
            return;
        }

#pragma warning disable IDISP001 // Dispose created.
        var stream = CreateOutputStream(createStreamFunc, totalLength);
#pragma warning restore IDISP001 // Dispose created.

        WriteNativeOutput(data, stream, totalLength);

        try
        {
            stream.Flush();
        }
        catch (Exception exception)
        {
            throw new OutputWriteException(exception);
        }
    }

    protected static int ValidateNativeOutputLength(nint rawLength, IntPtr data)
    {
        if (rawLength < 0 || rawLength > int.MaxValue || (rawLength > 0 && data == IntPtr.Zero))
        {
            throw new InvalidOperationException("The native renderer returned an invalid output buffer.");
        }

        return (int)rawLength;
    }

    protected abstract unsafe int GetGlobalSettingImpl(
        IntPtr settings,
        string name,
        byte* buffer,
        int bufferSize);

    protected abstract int GetOutputImpl(
        IntPtr converter,
        out IntPtr data);

    protected abstract IntPtr GetLibraryVersionImpl();

    protected abstract IntPtr GetPhaseDescriptionImpl(
        IntPtr converter,
        int phase);

    protected abstract IntPtr GetProgressStringImpl(
        IntPtr converter);

    private static IntPtr GetCallbackPointer(Delegate? callback) =>
        callback is null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate(callback);

    private static Stream CreateOutputStream(Func<int, Stream> createStreamFunc, int totalLength)
    {
        try
        {
            return createStreamFunc.Invoke(totalLength) ?? throw new ArgumentException("Create stream returned null");
        }
        catch (Exception exception)
        {
            throw new OutputWriteException(exception);
        }
    }

#if NET
    private static unsafe void WriteNativeOutput(
        IntPtr data,
        Stream stream,
        int totalLength)
    {
        try
        {
            stream.Write(new ReadOnlySpan<byte>((void*)data, totalLength));
        }
        catch (Exception exception)
        {
            throw new OutputWriteException(exception);
        }
    }
#else
    private static void WriteNativeOutput(
        IntPtr data,
        Stream stream,
        int totalLength)
    {
        (totalLength, var length) = CopyBuffer(data, stream, totalLength);

        while (totalLength > 0)
        {
            data = IntPtr.Add(data, length);
            (totalLength, length) = CopyBuffer(data, stream, totalLength);
        }
    }

    private static (int totalLength, int length) CopyBuffer(
        IntPtr data,
        Stream stream,
        int totalLength)
    {
        var length = Math.Min(totalLength, MaxCopyBufferSize);
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            Marshal.Copy(data, buffer, 0, length);
            try
            {
                stream.Write(buffer, 0, length);
            }
            catch (Exception exception)
            {
                throw new OutputWriteException(exception);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        totalLength -= length;
        return (totalLength, length);
    }
#endif
}
#pragma warning restore S6640
