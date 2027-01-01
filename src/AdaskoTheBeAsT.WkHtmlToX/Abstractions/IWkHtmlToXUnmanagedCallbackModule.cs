using System;

namespace AdaskoTheBeAsT.WkHtmlToX.Abstractions;

internal interface IWkHtmlToXUnmanagedCallbackModule
{
    void SetWarningCallbackPointer(IntPtr converter, IntPtr callback);

    void SetErrorCallbackPointer(IntPtr converter, IntPtr callback);

    void SetPhaseChangedCallbackPointer(IntPtr converter, IntPtr callback);

    void SetProgressChangedCallbackPointer(IntPtr converter, IntPtr callback);

    void SetFinishedCallbackPointer(IntPtr converter, IntPtr callback);
}
