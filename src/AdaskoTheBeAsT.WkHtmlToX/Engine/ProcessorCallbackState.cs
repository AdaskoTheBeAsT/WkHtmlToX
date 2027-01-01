using AdaskoTheBeAsT.Interop.Unmanaged;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

internal sealed class ProcessorCallbackState
{
    internal ProcessorBase? Processor { get; private set; }

    internal NativeCallbackExceptionBoundary Boundary { get; } = new();

    internal void Bind(ProcessorBase processor)
    {
        Processor = processor;
        Boundary.Reset();
    }

    internal void Reset()
    {
        Processor = null;
        Boundary.Reset();
    }
}
