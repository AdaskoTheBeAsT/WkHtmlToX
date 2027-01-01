using System.Runtime.InteropServices;
using AdaskoTheBeAsT.Interop.Unmanaged;

namespace AdaskoTheBeAsT.WkHtmlToX.Native;

#pragma warning disable S6640 // Unsafe pointers are required for direct unmanaged native ABI binding.
[NativeApi(CallingConvention.Cdecl)]
internal sealed partial class WkHtmlToXNativeApi
{
    [NativeExport("wkhtmltopdf_init")]
    internal partial int PdfInit(int useGraphics);

    [NativeExport("wkhtmltopdf_deinit")]
    internal partial int PdfDeinit();

    [NativeExport("wkhtmltopdf_extended_qt", Optional = true)]
    internal partial int PdfExtendedQt();

    [NativeExport("wkhtmltopdf_version")]
    internal partial nint PdfVersion();

    [NativeExport("wkhtmltopdf_create_global_settings")]
    internal partial nint PdfCreateGlobalSettings();

    [NativeExport("wkhtmltopdf_destroy_global_settings")]
    internal partial void PdfDestroyGlobalSettings(nint settings);

    [NativeExport("wkhtmltopdf_create_object_settings")]
    internal partial nint PdfCreateObjectSettings();

    [NativeExport("wkhtmltopdf_destroy_object_settings")]
    internal partial void PdfDestroyObjectSettings(nint settings);

    [NativeExport("wkhtmltopdf_set_global_setting")]
    internal partial int PdfSetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltopdf_get_global_setting")]
    internal unsafe partial int PdfGetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltopdf_set_object_setting")]
    internal partial int PdfSetObjectSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltopdf_get_object_setting")]
    internal unsafe partial int PdfGetObjectSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltopdf_create_converter")]
    internal partial nint PdfCreateConverter(nint globalSettings);

    [NativeExport("wkhtmltopdf_destroy_converter")]
    internal partial void PdfDestroyConverter(nint converter);

    [NativeExport("wkhtmltopdf_set_warning_callback")]
    internal partial void PdfSetWarningCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_error_callback")]
    internal partial void PdfSetErrorCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_phase_changed_callback")]
    internal partial void PdfSetPhaseChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_progress_changed_callback")]
    internal partial void PdfSetProgressChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_finished_callback")]
    internal partial void PdfSetFinishedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_convert")]
    internal partial int PdfConvert(nint converter);

    [NativeExport("wkhtmltopdf_add_object")]
    internal unsafe partial void PdfAddObject(nint converter, nint objectSettings, byte* data);

    [NativeExport("wkhtmltopdf_add_object")]
    internal partial void PdfAddObject(nint converter, nint objectSettings, [NativeUtf8] string data);

    [NativeExport("wkhtmltopdf_current_phase")]
    internal partial int PdfCurrentPhase(nint converter);

    [NativeExport("wkhtmltopdf_phase_description")]
    internal partial nint PdfPhaseDescription(nint converter, int phase);

    [NativeExport("wkhtmltopdf_progress_string")]
    internal partial nint PdfProgressString(nint converter);

    [NativeExport("wkhtmltopdf_phase_count")]
    internal partial int PdfPhaseCount(nint converter);

    [NativeExport("wkhtmltopdf_http_error_code")]
    internal partial int PdfHttpErrorCode(nint converter);

    [NativeExport("wkhtmltopdf_get_output")]
#if NET
    internal partial CLong PdfGetOutput(nint converter, out nint data);
#else
    internal partial int PdfGetOutput(nint converter, out nint data);
#endif

    [NativeExport("wkhtmltoimage_init")]
    internal partial int ImageInit(int useGraphics);

    [NativeExport("wkhtmltoimage_deinit")]
    internal partial int ImageDeinit();

    [NativeExport("wkhtmltoimage_extended_qt", Optional = true)]
    internal partial int ImageExtendedQt();

    [NativeExport("wkhtmltoimage_version")]
    internal partial nint ImageVersion();

    [NativeExport("wkhtmltoimage_create_global_settings")]
    internal partial nint ImageCreateGlobalSettings();

    [NativeExport("wkhtmltoimage_destroy_global_settings")]
    internal partial void ImageDestroyGlobalSettings(nint settings);

    [NativeExport("wkhtmltoimage_set_global_setting")]
    internal partial int ImageSetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltoimage_get_global_setting")]
    internal unsafe partial int ImageGetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltoimage_create_converter")]
    internal partial nint ImageCreateConverter(nint globalSettings, nint data);

    [NativeExport("wkhtmltoimage_destroy_converter")]
    internal partial void ImageDestroyConverter(nint converter);

    [NativeExport("wkhtmltoimage_set_warning_callback")]
    internal partial void ImageSetWarningCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_error_callback")]
    internal partial void ImageSetErrorCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_phase_changed_callback")]
    internal partial void ImageSetPhaseChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_progress_changed_callback")]
    internal partial void ImageSetProgressChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_finished_callback")]
    internal partial void ImageSetFinishedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_convert")]
    internal partial int ImageConvert(nint converter);

    [NativeExport("wkhtmltoimage_current_phase")]
    internal partial int ImageCurrentPhase(nint converter);

    [NativeExport("wkhtmltoimage_phase_description")]
    internal partial nint ImagePhaseDescription(nint converter, int phase);

    [NativeExport("wkhtmltoimage_progress_string")]
    internal partial nint ImageProgressString(nint converter);

    [NativeExport("wkhtmltoimage_phase_count")]
    internal partial int ImagePhaseCount(nint converter);

    [NativeExport("wkhtmltoimage_http_error_code")]
    internal partial int ImageHttpErrorCode(nint converter);

    [NativeExport("wkhtmltoimage_get_output")]
#if NET
    internal partial CLong ImageGetOutput(nint converter, out nint data);
#else
    internal partial int ImageGetOutput(nint converter, out nint data);
#endif
}
#pragma warning restore S6640
