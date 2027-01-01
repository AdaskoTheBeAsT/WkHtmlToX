using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using AdaskoTheBeAsT.Interop.Unmanaged;

namespace AdaskoTheBeAsT.WkHtmlToX.Native;

#pragma warning disable S6640 // Unsafe pointers are required for direct unmanaged native ABI binding.
[ExcludeFromCodeCoverage]
[NativeApi(CallingConvention.StdCall)]
internal sealed partial class WkHtmlToXWindowsNativeApi
    : IWkHtmlToXNativeApi
{
    [NativeExport("wkhtmltopdf_init")]
    public partial int PdfInit(int useGraphics);

    [NativeExport("wkhtmltopdf_deinit")]
    public partial int PdfDeinit();

    [NativeExport("wkhtmltopdf_extended_qt", Optional = true)]
    public partial int PdfExtendedQt();

    [NativeExport("wkhtmltopdf_version")]
    public partial nint PdfVersion();

    [NativeExport("wkhtmltopdf_create_global_settings")]
    public partial nint PdfCreateGlobalSettings();

    [NativeExport("wkhtmltopdf_destroy_global_settings")]
    public partial void PdfDestroyGlobalSettings(nint settings);

    [NativeExport("wkhtmltopdf_create_object_settings")]
    public partial nint PdfCreateObjectSettings();

    [NativeExport("wkhtmltopdf_destroy_object_settings")]
    public partial void PdfDestroyObjectSettings(nint settings);

    [NativeExport("wkhtmltopdf_set_global_setting")]
    public partial int PdfSetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltopdf_get_global_setting")]
    public unsafe partial int PdfGetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltopdf_set_object_setting")]
    public partial int PdfSetObjectSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltopdf_get_object_setting")]
    public unsafe partial int PdfGetObjectSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltopdf_create_converter")]
    public partial nint PdfCreateConverter(nint globalSettings);

    [NativeExport("wkhtmltopdf_destroy_converter")]
    public partial void PdfDestroyConverter(nint converter);

    [NativeExport("wkhtmltopdf_set_warning_callback")]
    public partial void PdfSetWarningCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_error_callback")]
    public partial void PdfSetErrorCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_phase_changed_callback")]
    public partial void PdfSetPhaseChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_progress_changed_callback")]
    public partial void PdfSetProgressChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_set_finished_callback")]
    public partial void PdfSetFinishedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltopdf_convert")]
    public partial int PdfConvert(nint converter);

    [NativeExport("wkhtmltopdf_add_object")]
    public unsafe partial void PdfAddObject(nint converter, nint objectSettings, byte* data);

    [NativeExport("wkhtmltopdf_add_object")]
    public partial void PdfAddObject(nint converter, nint objectSettings, [NativeUtf8] string data);

    [NativeExport("wkhtmltopdf_current_phase")]
    public partial int PdfCurrentPhase(nint converter);

    [NativeExport("wkhtmltopdf_phase_description")]
    public partial nint PdfPhaseDescription(nint converter, int phase);

    [NativeExport("wkhtmltopdf_progress_string")]
    public partial nint PdfProgressString(nint converter);

    [NativeExport("wkhtmltopdf_phase_count")]
    public partial int PdfPhaseCount(nint converter);

    [NativeExport("wkhtmltopdf_http_error_code")]
    public partial int PdfHttpErrorCode(nint converter);

    [NativeExport("wkhtmltopdf_get_output")]
#if NET
    public partial CLong PdfGetOutput(nint converter, out nint data);
#else
    public partial int PdfGetOutput(nint converter, out nint data);
#endif

    [NativeExport("wkhtmltoimage_init")]
    public partial int ImageInit(int useGraphics);

    [NativeExport("wkhtmltoimage_deinit")]
    public partial int ImageDeinit();

    [NativeExport("wkhtmltoimage_extended_qt", Optional = true)]
    public partial int ImageExtendedQt();

    [NativeExport("wkhtmltoimage_version")]
    public partial nint ImageVersion();

    [NativeExport("wkhtmltoimage_create_global_settings")]
    public partial nint ImageCreateGlobalSettings();

    // Upstream lib.def omits wkhtmltoimage_destroy_global_settings, so Win32 x86 exports only the stdcall-decorated name
    // (without leading underscore in MinGW builds such as 0.12.6, and with leading underscore in MSVC builds such as 0.12.5).
    [NativeExport(
        "wkhtmltoimage_destroy_global_settings",
        AlternateNames = ["wkhtmltoimage_destroy_global_settings@4", "_wkhtmltoimage_destroy_global_settings@4"])]
    public partial void ImageDestroyGlobalSettings(nint settings);

    [NativeExport("wkhtmltoimage_set_global_setting")]
    public partial int ImageSetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        [NativeUtf8] string? value);

    [NativeExport("wkhtmltoimage_get_global_setting")]
    public unsafe partial int ImageGetGlobalSetting(
        nint settings,
        [NativeUtf8] string name,
        byte* value,
        int valueSize);

    [NativeExport("wkhtmltoimage_create_converter")]
    public partial nint ImageCreateConverter(nint globalSettings, nint data);

    [NativeExport("wkhtmltoimage_destroy_converter")]
    public partial void ImageDestroyConverter(nint converter);

    [NativeExport("wkhtmltoimage_set_warning_callback")]
    public partial void ImageSetWarningCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_error_callback")]
    public partial void ImageSetErrorCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_phase_changed_callback")]
    public partial void ImageSetPhaseChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_progress_changed_callback")]
    public partial void ImageSetProgressChangedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_set_finished_callback")]
    public partial void ImageSetFinishedCallback(nint converter, nint callback);

    [NativeExport("wkhtmltoimage_convert")]
    public partial int ImageConvert(nint converter);

    [NativeExport("wkhtmltoimage_current_phase")]
    public partial int ImageCurrentPhase(nint converter);

    [NativeExport("wkhtmltoimage_phase_description")]
    public partial nint ImagePhaseDescription(nint converter, int phase);

    [NativeExport("wkhtmltoimage_progress_string")]
    public partial nint ImageProgressString(nint converter);

    [NativeExport("wkhtmltoimage_phase_count")]
    public partial int ImagePhaseCount(nint converter);

    [NativeExport("wkhtmltoimage_http_error_code")]
    public partial int ImageHttpErrorCode(nint converter);

    [NativeExport("wkhtmltoimage_get_output")]
#if NET
    public partial CLong ImageGetOutput(nint converter, out nint data);
#else
    public partial int ImageGetOutput(nint converter, out nint data);
#endif
}
#pragma warning restore S6640
