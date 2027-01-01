using System;
using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Interop.Execution;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

internal sealed class WkHtmlToXWorker : IExecutionWorker<WkHtmlToXSession>, IExecutionReentrancyGuard
{
    private readonly ExecutionWorker<WkHtmlToXSession> _worker;
    private readonly WkHtmlToXSessionFactory? _nativeFactory;
    private WkHtmlToXEngine? _engine;

    internal WkHtmlToXWorker(
        IExecutionSessionFactory<WkHtmlToXSession> sessionFactory,
        ExecutionWorkerOptions options)
    {
        ShutdownMode = options.ShutdownMode;
        DisposeTimeout = options.DisposeTimeout;
        _nativeFactory = sessionFactory as WkHtmlToXSessionFactory;
        _nativeFactory?.ReserveOwnership();
        try
        {
            _worker = new ExecutionWorker<WkHtmlToXSession>(sessionFactory, GuardOptions(options));
        }
        catch
        {
            _nativeFactory?.ReleaseOwnership();
            throw;
        }
    }

    public event EventHandler<WorkerFaultedEventArgs>? WorkerFaulted
    {
        add => _worker.WorkerFaulted += value;
        remove => _worker.WorkerFaulted -= value;
    }

    public bool IsFaulted => _worker.IsFaulted;

    public Exception? Fault => _worker.Fault;

    public int QueueDepth => _worker.QueueDepth;

    public string? Name => _worker.Name;

    public bool IsReentrantThread => _worker.IsReentrantThread || _nativeFactory?.IsCurrentThread == true;

    internal ExecutionShutdownMode ShutdownMode { get; }

    internal TimeSpan DisposeTimeout { get; }

    public ExecutionWorkerSnapshot GetSnapshot() => _worker.GetSnapshot();

    public void Initialize() => _worker.Initialize();

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _worker.InitializeAsync(cancellationToken);

    public Task ExecuteAsync(
        Action<WkHtmlToXSession, CancellationToken> action,
        ExecutionRequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        _worker.ExecuteAsync(action, options, cancellationToken);

    public Task<TResult> ExecuteAsync<TResult>(
        Func<WkHtmlToXSession, CancellationToken, TResult> action,
        ExecutionRequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        _worker.ExecuteAsync(action, options, cancellationToken);

    public ValueTask ExecuteValueAsync(
        Action<WkHtmlToXSession, CancellationToken> action,
        ExecutionRequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        _worker.ExecuteValueAsync(action, options, cancellationToken);

    public ValueTask<TResult> ExecuteValueAsync<TResult>(
        Func<WkHtmlToXSession, CancellationToken, TResult> action,
        ExecutionRequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        _worker.ExecuteValueAsync(action, options, cancellationToken);

    public Task ShutdownAsync(
        ExecutionShutdownMode? shutdownMode = null,
        CancellationToken cancellationToken = default)
    {
        if (_engine is not null)
        {
            return shutdownMode.HasValue
                ? _engine.ShutdownAsync(shutdownMode.Value, cancellationToken)
                : _engine.ShutdownAsync(cancellationToken);
        }

        return ShutdownNativeAsync(shutdownMode, cancellationToken);
    }

    public void Dispose()
    {
        if (_engine is not null)
        {
#pragma warning disable IDISP007 // Route container disposal through the pipeline coordinator, not around it.
            _engine.Dispose();
#pragma warning restore IDISP007
            return;
        }

        _worker.Dispose();

        // A synchronous timeout abandons only this wait. Keep the lease until exit.
        _ = DisposeNativeAsync(shutdownMode: null);
    }

#pragma warning disable IDISP007 // The engine coordinates disposal of this worker and its admitted pipeline.
    public ValueTask DisposeAsync() => _engine?.DisposeAsync() ?? DisposeNativeValueAsync();
#pragma warning restore IDISP007

    internal void CoordinateShutdown(WkHtmlToXEngine engine) => _engine = engine;

    internal Task DisposeNativeAsync(ExecutionShutdownMode? shutdownMode = null)
    {
        ThrowIfReentrant();
        return DisposeNativeCoreAsync(shutdownMode);
    }

    private static async Task WaitWithCancellationAsync(Task task, CancellationToken cancellationToken)
    {
        var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
#if NET
        await using var registration = cancellationToken.Register(() => canceled.TrySetCanceled(cancellationToken)).ConfigureAwait(false);
#else
        using var registration = cancellationToken.Register(() => canceled.TrySetCanceled(cancellationToken));
#endif
#pragma warning disable VSTHRD003 // Cancellation abandons only this caller's wait on shared teardown.
        var completed = await Task.WhenAny(task, canceled.Task).ConfigureAwait(false);
        await completed.ConfigureAwait(false);
#pragma warning restore VSTHRD003
    }

    private async ValueTask DisposeNativeValueAsync()
    {
        ThrowIfReentrant();
        await _worker.DisposeAsync().ConfigureAwait(false);
        _nativeFactory?.ReleaseOwnership();
    }

    private async Task DisposeNativeCoreAsync(ExecutionShutdownMode? shutdownMode)
    {
        if (shutdownMode.HasValue)
        {
            await _worker.ShutdownAsync(shutdownMode.Value, CancellationToken.None).ConfigureAwait(false);
        }
        else
        {
            await _worker.DisposeAsync().ConfigureAwait(false);
        }

        _nativeFactory?.ReleaseOwnership();
    }

    private Task ShutdownNativeAsync(
        ExecutionShutdownMode? shutdownMode,
        CancellationToken cancellationToken)
    {
        var teardown = DisposeNativeAsync(shutdownMode);
        return cancellationToken.CanBeCanceled ? WaitWithCancellationAsync(teardown, cancellationToken) : teardown;
    }

    private void ThrowIfReentrant()
    {
        if (IsReentrantThread)
        {
            throw new InvalidOperationException("Worker startup hooks, native callbacks, and stream operations must not reenter the engine or its lifecycle.");
        }
    }

    private ExecutionWorkerOptions GuardOptions(ExecutionWorkerOptions options)
    {
        var onWorkerThreadStart = options.OnWorkerThreadStart;

        // The options monitor can share its value. Wrap hooks on a separate instance.
        return new ExecutionWorkerOptions
        {
            Name = options.Name,
            UseStaThread = options.UseStaThread,
            MaxOperationsPerSession = options.MaxOperationsPerSession,
            DisposeTimeout = options.DisposeTimeout,
            Diagnostics = options.Diagnostics,
            QueueCapacity = options.QueueCapacity,
            ShutdownMode = options.ShutdownMode,
            MaxStackSize = options.MaxStackSize,
            BeforeThreadStart = options.BeforeThreadStart,
            OnWorkerThreadStart = () =>
            {
                // Recognize the owning thread before user hooks or native session creation.
                _nativeFactory?.BindCurrentThread();
                onWorkerThreadStart?.Invoke();
            },
            CreateWorkerThreadScope = options.CreateWorkerThreadScope,
            RejectReentrantCalls = true,
        };
    }
}
