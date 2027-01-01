using System;
using System.Diagnostics.CodeAnalysis;
using AdaskoTheBeAsT.WkHtmlToX.Abstractions;

namespace AdaskoTheBeAsT.WkHtmlToX.Modules;

#pragma warning disable S6640 // Unsafe buffer pointers are bounded and validated in the base module.
[ExcludeFromCodeCoverage]
internal sealed class WkHtmlToImageModule
    : WkHtmlToXModule,
        IWkHtmlToImageModule
{
    public override int Initialize(
        int useGraphics) =>
        Api.ImageInit(useGraphics);

    public override int Terminate() => Api.ImageDeinit();

    public override int ExtendedQt() => Api.ImageExtendedQt();

    public override IntPtr CreateGlobalSettings() => Api.ImageCreateGlobalSettings();

    public override void DestroyGlobalSetting(
        IntPtr settings) =>
        Api.ImageDestroyGlobalSettings(settings);

    public override int SetGlobalSetting(
        IntPtr settings,
        string name,
        string? value) =>
        Api.ImageSetGlobalSetting(
            settings,
            name,
            value);

    public override IntPtr CreateConverter(
        IntPtr globalSettings) =>
        Api.ImageCreateConverter(globalSettings, IntPtr.Zero);

    public override void DestroyConverter(
        IntPtr converter) =>
        Api.ImageDestroyConverter(converter);

    public override void SetWarningCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.ImageSetWarningCallback(
            converter,
            callback);

    public override void SetErrorCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.ImageSetErrorCallback(
            converter,
            callback);

    public override void SetPhaseChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.ImageSetPhaseChangedCallback(
            converter,
            callback);

    public override void SetProgressChangedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.ImageSetProgressChangedCallback(
            converter,
            callback);

    public override void SetFinishedCallbackPointer(
        IntPtr converter,
        IntPtr callback) =>
        Api.ImageSetFinishedCallback(
            converter,
            callback);

    public override bool Convert(
        IntPtr converter) =>
        Api.ImageConvert(converter) != 0;

    public override int GetCurrentPhase(
        IntPtr converter) =>
        Api.ImageCurrentPhase(
            converter);

    public override int GetPhaseCount(
        IntPtr converter) =>
        Api.ImagePhaseCount(
            converter);

    public override int GetHttpErrorCode(
        IntPtr converter) =>
        Api.ImageHttpErrorCode(
            converter);

    protected override unsafe int GetGlobalSettingImpl(
        IntPtr settings,
        string name,
        byte* buffer,
        int bufferSize) =>
        Api.ImageGetGlobalSetting(
            settings,
            name,
            buffer,
            bufferSize);

    protected override int GetOutputImpl(
        IntPtr converter,
        out IntPtr data)
    {
#if NET
        var rawLength = Api.ImageGetOutput(converter, out var rawData).Value;
        data = rawData;
        return ValidateNativeOutputLength(rawLength, data);
#else
        var length = Api.ImageGetOutput(converter, out var rawData);
        data = rawData;
        return length;
#endif
    }

    protected override IntPtr GetLibraryVersionImpl() =>
        Api.ImageVersion();

    protected override IntPtr GetPhaseDescriptionImpl(
        IntPtr converter,
        int phase) =>
        Api.ImagePhaseDescription(
            converter,
            phase);

    protected override IntPtr GetProgressStringImpl(
        IntPtr converter) =>
        Api.ImageProgressString(
            converter);
}
#pragma warning restore S6640
