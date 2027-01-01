using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Interop.Execution;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

public sealed partial class WkHtmlToXEngine
{
    /// <summary>Stops admission and joins the whole pipeline using the configured worker shutdown policy.</summary>
    /// <remarks>Cancellation limits only this wait. Repeated calls join the same shutdown.</remarks>
    /// <param name="cancellationToken">Cancels only the caller's wait.</param>
    public Task ShutdownAsync(CancellationToken cancellationToken = default) =>
        _pipeline.ShutdownAsync(shutdownMode: null, cancellationToken);

    /// <summary>Stops admission and joins input, native execution, delivery, and owned worker teardown.</summary>
    /// <remarks>The first shutdown call selects the policy. CancelPending never interrupts active native work or stream I/O.</remarks>
    /// <param name="shutdownMode">Whether to drain admitted requests or skip requests not yet in native execution.</param>
    /// <param name="cancellationToken">Cancels only the caller's wait.</param>
    public Task ShutdownAsync(ExecutionShutdownMode shutdownMode, CancellationToken cancellationToken = default) =>
        _pipeline.ShutdownAsync(shutdownMode, cancellationToken);

    public void Dispose() => _pipeline.Dispose();

    public ValueTask DisposeAsync() => _pipeline.DisposeAsync();

    private Task OnPipelineDrainedAsync(ExecutionShutdownMode effectiveMode)
    {
        if (!_ownsWorker)
        {
            return Task.CompletedTask;
        }

        if (_worker is WkHtmlToXWorker nativeWorker)
        {
            return nativeWorker.DisposeNativeAsync(effectiveMode);
        }

#pragma warning disable IDISP007 // Ownership is explicit; DI registers the engine as the worker lifecycle coordinator.
        return _worker.DisposeAsync().AsTask();
#pragma warning restore IDISP007
    }
}
