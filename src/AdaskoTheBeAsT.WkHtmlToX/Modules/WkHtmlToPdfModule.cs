using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Abstractions;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;

namespace AdaskoTheBeAsT.WkHtmlToX.Modules;

#pragma warning disable S6640 // Unsafe stackalloc and fixed pins are bounded and validated.
[ExcludeFromCodeCoverage]
internal sealed class WkHtmlToPdfModule
    : WkHtmlToXModule,
        IWkHtmlToPdfModule
{
    public override int Initialize(
        int useGraphics) =>
        Api.PdfInit(useGraphics);

    public override int Terminate() => Api.PdfDeinit();

    public override int ExtendedQt() => Api.PdfExtendedQt();

    public override IntPtr CreateGlobalSettings() => Api.PdfCreateGlobalSettings();

    public override void DestroyGlobalSetting(
        IntPtr settings) =>
        Api.PdfDestroyGlobalSettings(settings);

    public override int SetGlobalSetting(
        IntPtr settings,
        string name,
        string? value) =>
        Api.PdfSetGlobalSetting(settings, name, value);

    public override IntPtr CreateConverter(
        IntPtr globalSettings) =>
        Api.PdfCreateConverter(globalSettings);

    public override void DestroyConverter(
        IntPtr converter) =>
        Api.PdfDestroyConverter(converter);

    public override void SetWarningCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.PdfSetWarningCallback(converter, callback);

    public override void SetErrorCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.PdfSetErrorCallback(converter, callback);

    public override void SetPhaseChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.PdfSetPhaseChangedCallback(converter, callback);

    public override void SetProgressChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.PdfSetProgressChangedCallback(converter, callback);

    public override void SetFinishedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.PdfSetFinishedCallback(converter, callback);

    public override bool Convert(
        IntPtr converter) =>
        Api.PdfConvert(converter) != 0;

    public override int GetCurrentPhase(
        IntPtr converter) =>
        Api.PdfCurrentPhase(converter);

    public override int GetPhaseCount(
        IntPtr converter) =>
        Api.PdfPhaseCount(converter);

    public override int GetHttpErrorCode(
        IntPtr converter) =>
        Api.PdfHttpErrorCode(converter);

    public IntPtr CreateObjectSettings() => Api.PdfCreateObjectSettings();

    public void DestroyObjectSetting(
        IntPtr settings) =>
        Api.PdfDestroyObjectSettings(settings);

    public int SetObjectSetting(
        IntPtr settings,
        string name,
        string? value) =>
        Api.PdfSetObjectSetting(settings, name, value);

    public unsafe string GetObjectSetting(
        IntPtr settings,
        string name)
    {
        var buffer = stackalloc byte[MaxBufferSize];
        var retVal = Api.PdfGetObjectSetting(
            settings,
            name,
            buffer,
            MaxBufferSize);

        if (retVal != 1)
        {
            throw new GetObjectSettingsFailedException($"GetObjectSettings failed for obtaining setting={name}");
        }

        try
        {
            return NativeUtf8View.FromNullTerminated((nint)buffer, MaxBufferSize - 1)
                .ToManagedString(throwOnInvalidBytes: false);
        }
        catch (InvalidDataException ex)
        {
            throw new GetObjectSettingsFailedException(
                $"GetObjectSettings failed for obtaining setting={name}. Returned value was not null-terminated.",
                ex);
        }
    }

    public unsafe void AddObject(
        IntPtr converter,
        IntPtr objectSettings,
        byte[]? data)
    {
        if (data is null)
        {
            Api.PdfAddObject(converter, objectSettings, (byte*)null);
            return;
        }

        if (data.Length == 0)
        {
            byte empty = 0;
            Api.PdfAddObject(converter, objectSettings, &empty);
            return;
        }

        fixed (byte* ptr = data)
        {
            Api.PdfAddObject(converter, objectSettings, ptr);
        }
    }

    public void AddObject(
        IntPtr converter,
        IntPtr objectSettings,
        string data) =>
        Api.PdfAddObject(converter, objectSettings, data);

    protected override unsafe int GetGlobalSettingImpl(
        IntPtr settings,
        string name,
        byte* buffer,
        int bufferSize) =>
        Api.PdfGetGlobalSetting(
            settings,
            name,
            buffer,
            bufferSize);

    protected override int GetOutputImpl(
        IntPtr converter,
        out IntPtr data)
    {
#if NET
        var rawLength = Api.PdfGetOutput(converter, out var rawData).Value;
        data = rawData;
        return ValidateNativeOutputLength(rawLength, data);
#else
        var length = Api.PdfGetOutput(converter, out var rawData);
        data = rawData;
        return length;
#endif
    }

    protected override IntPtr GetLibraryVersionImpl() => Api.PdfVersion();

    protected override IntPtr GetPhaseDescriptionImpl(
        IntPtr converter,
        int phase) =>
        Api.PdfPhaseDescription(converter, phase);

    protected override IntPtr GetProgressStringImpl(
        IntPtr converter) =>
        Api.PdfProgressString(converter);
}
#pragma warning restore S6640
