using System;

namespace AdaskoTheBeAsT.WkHtmlToX.Abstractions;

internal interface IProcessorCallbackLifecycle
{
    void QuiesceCallbacks(Action onNativeClose);
}
