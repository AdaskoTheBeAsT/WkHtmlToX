#if NET
using System.Runtime.InteropServices;
#endif

namespace AdaskoTheBeAsT.WkHtmlToX.Native;

#pragma warning disable S6640 // Unsafe pointers are required for direct unmanaged native ABI binding.
internal interface IWkHtmlToXNativeApi
{
    int PdfInit(int useGraphics);

    int PdfDeinit();

    int PdfExtendedQt();

    nint PdfVersion();

    nint PdfCreateGlobalSettings();

    void PdfDestroyGlobalSettings(nint settings);

    nint PdfCreateObjectSettings();

    void PdfDestroyObjectSettings(nint settings);

    int PdfSetGlobalSetting(nint settings, string name, string? value);

    unsafe int PdfGetGlobalSetting(nint settings, string name, byte* value, int valueSize);

    int PdfSetObjectSetting(nint settings, string name, string? value);

    unsafe int PdfGetObjectSetting(nint settings, string name, byte* value, int valueSize);

    nint PdfCreateConverter(nint globalSettings);

    void PdfDestroyConverter(nint converter);

    void PdfSetWarningCallback(nint converter, nint callback);

    void PdfSetErrorCallback(nint converter, nint callback);

    void PdfSetPhaseChangedCallback(nint converter, nint callback);

    void PdfSetProgressChangedCallback(nint converter, nint callback);

    void PdfSetFinishedCallback(nint converter, nint callback);

    int PdfConvert(nint converter);

    unsafe void PdfAddObject(nint converter, nint objectSettings, byte* data);

    void PdfAddObject(nint converter, nint objectSettings, string data);

    int PdfCurrentPhase(nint converter);

    nint PdfPhaseDescription(nint converter, int phase);

    nint PdfProgressString(nint converter);

    int PdfPhaseCount(nint converter);

    int PdfHttpErrorCode(nint converter);

#if NET
    CLong PdfGetOutput(nint converter, out nint data);
#else
    int PdfGetOutput(nint converter, out nint data);
#endif

    int ImageInit(int useGraphics);

    int ImageDeinit();

    int ImageExtendedQt();

    nint ImageVersion();

    nint ImageCreateGlobalSettings();

    void ImageDestroyGlobalSettings(nint settings);

    int ImageSetGlobalSetting(nint settings, string name, string? value);

    unsafe int ImageGetGlobalSetting(nint settings, string name, byte* value, int valueSize);

    nint ImageCreateConverter(nint globalSettings, nint data);

    void ImageDestroyConverter(nint converter);

    void ImageSetWarningCallback(nint converter, nint callback);

    void ImageSetErrorCallback(nint converter, nint callback);

    void ImageSetPhaseChangedCallback(nint converter, nint callback);

    void ImageSetProgressChangedCallback(nint converter, nint callback);

    void ImageSetFinishedCallback(nint converter, nint callback);

    int ImageConvert(nint converter);

    int ImageCurrentPhase(nint converter);

    nint ImagePhaseDescription(nint converter, int phase);

    nint ImageProgressString(nint converter);

    int ImagePhaseCount(nint converter);

    int ImageHttpErrorCode(nint converter);

#if NET
    CLong ImageGetOutput(nint converter, out nint data);
#else
    int ImageGetOutput(nint converter, out nint data);
#endif
}
#pragma warning restore S6640
