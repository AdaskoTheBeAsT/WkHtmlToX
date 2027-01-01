using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Abstractions;
using AdaskoTheBeAsT.WkHtmlToX.EventDefinitions;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;
using AdaskoTheBeAsT.WkHtmlToX.Utils;
using ErrorEventArgs = AdaskoTheBeAsT.WkHtmlToX.EventDefinitions.ErrorEventArgs;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

internal abstract class ProcessorBase
    : IProcessorCallbackLifecycle
{
    private static readonly IReadOnlyList<string> EmptyWarnings = Array.AsReadOnly(Array.Empty<string>());

    private readonly WkHtmlToXConfiguration _configuration;
    private readonly List<string> _warnings = [];
    private readonly NativeCallbackShutdownCoordinator _callbackShutdown = new();
    private bool _hasRegisteredCallbacks;

    protected ProcessorBase(WkHtmlToXConfiguration configuration)
    {
        _configuration = configuration.Snapshot();
    }

    public ISettings? ProcessingDocument { get; internal set; }

    protected internal bool HasRegisteredCallbacks => _hasRegisteredCallbacks;

    protected abstract IWkHtmlToXModule Module { get; }

    public void QuiesceCallbacks(Action onNativeClose)
    {
        var result = _callbackShutdown.Shutdown(
            Timeout.InfiniteTimeSpan,
            onNativeClose: onNativeClose);
        if (result.CloseException is not null)
        {
            ExceptionDispatchInfo.Capture(result.CloseException).Throw();
        }
    }

    internal bool TryEnterCallback(out NativeCallbackActivityScope scope) =>
        _callbackShutdown.TryEnterCallback(out scope);

    protected internal void RegisterEvents(IntPtr converter)
    {
        if (converter == IntPtr.Zero)
        {
            throw new ArgumentException("converter pointer cannot be zero", nameof(converter));
        }

        if (Module is IWkHtmlToXUnmanagedCallbackModule unmanagedModule)
        {
            RegisterUnmanagedEvents(unmanagedModule, converter);
        }
        else
        {
            RegisterManagedEvents(converter);
        }

        _hasRegisteredCallbacks = true;
    }

    protected internal void ReleaseRegisteredCallbacks()
    {
        _hasRegisteredCallbacks = false;
    }

    protected internal void OnPhaseChanged(IntPtr converter)
    {
        if (_configuration.PhaseChangedAction == null)
        {
            return;
        }

        var phaseCount = GetPhaseCount(converter);
        var currentPhase = GetCurrentPhase(converter);
        var phaseDescription = GetPhaseDescription(converter, currentPhase);

        var eventArgs = new PhaseChangedEventArgs(
            ProcessingDocument,
            phaseCount,
            currentPhase,
            phaseDescription);

        _configuration.PhaseChangedAction?.Invoke(eventArgs);
    }

    protected internal void OnProgressChanged(IntPtr converter, int progress)
    {
        if (_configuration.ProgressChangedAction == null)
        {
            return;
        }

        var progressDescription = GetProgressDescription(converter);
        var eventArgs = new ProgressChangedEventArgs(
            ProcessingDocument,
            progress,
            progressDescription);

        _configuration.ProgressChangedAction?.Invoke(eventArgs);
    }

    protected internal void OnFinished(int success)
    {
        if (_configuration.FinishedAction == null)
        {
            return;
        }

        var eventArgs = new FinishedEventArgs(
            ProcessingDocument,
            success == 1);

        _configuration.FinishedAction?.Invoke(eventArgs);
    }

    protected internal void OnError(string? message)
    {
        if (_configuration.ErrorAction == null)
        {
            return;
        }

        var eventArgs = new ErrorEventArgs(
            ProcessingDocument,
            message ?? string.Empty);

        _configuration.ErrorAction?.Invoke(eventArgs);
    }

    protected internal void OnWarning(string? message)
    {
        RecordWarning(message ?? string.Empty);

        var eventArgs = new WarningEventArgs(
            ProcessingDocument,
            message ?? string.Empty);

        _configuration.WarningAction?.Invoke(eventArgs);
    }

    protected internal ConversionResult ExecuteConversion(
        ISettings document,
        Func<IntPtr> createConverter,
        IWkHtmlToXModule module,
        Func<int, Stream> createStreamFunc,
        CancellationToken cancellationToken)
    {
#if NET
        ObjectDisposedException.ThrowIf(!_callbackShutdown.TryEnterSubmission(out var submissionScope), this);
#else
        if (!_callbackShutdown.TryEnterSubmission(out var submissionScope))
        {
            throw new ObjectDisposedException(GetType().Name);
        }
#endif

        using (submissionScope)
        using (var callbackStateLease = NativeCallbackStatePool<ProcessorCallbackState>.RentLease(static state => state.Reset()))
        {
            var callbackState = callbackStateLease.State;
            callbackState.Bind(this);
            using var callbackScope = ProcessorNativeCallbacks.PushState(callbackState);

            var (failureKind, httpErrorCode, failure) = RunNativeConversion(
                document,
                createConverter,
                module,
                createStreamFunc,
                cancellationToken);

            var callbackFailure = callbackState.Boundary.CapturedException;
            failureKind = callbackFailure is not null && failureKind == ConversionFailureKind.None
                ? ConversionFailureKind.CallbackError
                : failureKind;

            var warnings = _warnings.Count == 0
                ? EmptyWarnings
                : Array.AsReadOnly(_warnings.ToArray());

            return new ConversionResult(
                failureKind,
                httpErrorCode,
                failure,
                callbackFailure,
                warnings);
        }
    }

    protected internal void ApplyConfig(IntPtr config, ISettings? settings, bool useGlobal, string? prefix = null)
    {
        if (settings is null)
        {
            return;
        }

#pragma warning disable S3011 // Make sure that this accessibility bypass is safe here.
        const BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
#pragma warning restore S3011 // Make sure that this accessibility bypass is safe here.

        foreach (var prop in settings.GetType().GetProperties(bindingFlags))
        {
            var propValue = prop.GetValue(settings);
            if (propValue == null)
            {
                continue;
            }

            var attribute = prop.GetCustomAttribute<WkHtmlAttribute>();
            if (attribute != null
                && propValue is ISettings propSettings)
            {
                ApplyConfig(config, propSettings, useGlobal, attribute.Name);
            }
            else if (attribute != null)
            {
                Apply(config, prefix, attribute.Name, propValue, useGlobal);
            }
            else if (propValue is ISettings propSettings2)
            {
                ApplyConfig(config, propSettings2, useGlobal);
            }
        }
    }

    protected internal void Apply(IntPtr config, string? prefix, string name, object value, bool useGlobal)
    {
#if NET
        ArgumentNullException.ThrowIfNull(value);
#else
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }
#endif
        var type = value.GetType();

        var setter = GetApplySettingFunc(useGlobal);
        var localName = string.IsNullOrEmpty(prefix) ? name : $"{prefix}.{name}";

        if (typeof(bool) == type)
        {
            ApplySetting(setter, config, localName, (bool)value ? "true" : "false");
        }
        else if (typeof(double) == type)
        {
            ApplySetting(setter, config, localName, ((double)value).ToString("0.##", CultureInfo.InvariantCulture));
        }
#pragma warning disable REFL040
        else if (typeof(Dictionary<string, string>).IsAssignableFrom(type))
#pragma warning restore REFL040
        {
            var dictionary = (Dictionary<string, string>)value;
            var index = 0;

            foreach (var pair in dictionary)
            {
                if (pair.Key == null || pair.Value == null)
                {
                    continue;
                }

                // https://github.com/wkhtmltopdf/wkhtmltopdf/blob/c754e38b074a75a51327df36c4a53f8962020510/src/lib/reflect.hh#L192
                ApplySetting(setter, config, $"{localName}.append", text: null);
                ApplySetting(setter, config, $"{localName}[{index.ToString(CultureInfo.InvariantCulture)}]", $"{pair.Key}\n{pair.Value}");

                index++;
            }
        }
        else
        {
            ApplySetting(setter, config, localName, value.ToString());
        }
    }

    protected internal abstract Func<IntPtr, string, string?, int> GetApplySettingFunc(bool useGlobal);

    protected internal abstract int GetCurrentPhase(IntPtr converter);

    protected internal abstract int GetPhaseCount(IntPtr converter);

    protected internal abstract string GetPhaseDescription(
        IntPtr converter,
        int phase);

    protected internal abstract string GetProgressDescription(
        IntPtr converter);

    protected internal abstract void SetWarningCallback(
        IntPtr converter,
        StringCallback callback);

    protected internal abstract void SetErrorCallback(
        IntPtr converter,
        StringCallback callback);

    protected internal abstract void SetPhaseChangedCallback(
        IntPtr converter,
        VoidCallback callback);

    protected internal abstract void SetProgressChangedCallback(
        IntPtr converter,
        IntCallback callback);

    protected internal abstract void SetFinishedCallback(
        IntPtr converter,
        IntCallback callback);

    private static void ApplySetting(
        Func<IntPtr, string, string?, int> setter,
        IntPtr pointer,
        string key,
        string? text)
    {
        if (setter.Invoke(pointer, key, text) != 1)
        {
            // Never include setting values (which can contain credentials or HTML).
            throw new ArgumentException($"The native renderer rejected setting '{key}'.");
        }
    }

    private static (ConversionFailureKind kind, Exception? failure) WriteOutput(
        IWkHtmlToXModule module,
        IntPtr converter,
        Func<int, Stream> createStreamFunc,
        CancellationToken cancellationToken)
    {
        try
        {
            module.GetOutput(converter, createStreamFunc);
            return (kind: ConversionFailureKind.None, failure: null);
        }
        catch (OutputWriteException exception)
        {
            var kind = exception.InnerException is OperationCanceledException && cancellationToken.IsCancellationRequested
                ? ConversionFailureKind.Cancellation
                : ConversionFailureKind.OutputWriteError;
            return (kind, failure: exception.InnerException);
        }
    }

    private void RegisterUnmanagedEvents(
        IWkHtmlToXUnmanagedCallbackModule unmanagedModule,
        IntPtr converter)
    {
        if (_configuration.PhaseChangedAction != null)
        {
            unmanagedModule.SetPhaseChangedCallbackPointer(converter, ProcessorNativeCallbacks.PhaseChangedPointer);
        }

        if (_configuration.ProgressChangedAction != null)
        {
            unmanagedModule.SetProgressChangedCallbackPointer(converter, ProcessorNativeCallbacks.ProgressChangedPointer);
        }

        if (_configuration.FinishedAction != null)
        {
            unmanagedModule.SetFinishedCallbackPointer(converter, ProcessorNativeCallbacks.FinishedPointer);
        }

        unmanagedModule.SetWarningCallbackPointer(converter, ProcessorNativeCallbacks.WarningPointer);

        if (_configuration.ErrorAction != null)
        {
            unmanagedModule.SetErrorCallbackPointer(converter, ProcessorNativeCallbacks.ErrorPointer);
        }
    }

    private void RegisterManagedEvents(IntPtr converter)
    {
        if (_configuration.PhaseChangedAction != null)
        {
            SetPhaseChangedCallback(converter, ProcessorNativeCallbacks.PhaseChangedManagedDelegate);
        }

        if (_configuration.ProgressChangedAction != null)
        {
            SetProgressChangedCallback(converter, ProcessorNativeCallbacks.ProgressChangedManagedDelegate);
        }

        if (_configuration.FinishedAction != null)
        {
            SetFinishedCallback(converter, ProcessorNativeCallbacks.FinishedManagedDelegate);
        }

        SetWarningCallback(converter, ProcessorNativeCallbacks.WarningManagedDelegate);

        if (_configuration.ErrorAction != null)
        {
            SetErrorCallback(converter, ProcessorNativeCallbacks.ErrorManagedDelegate);
        }
    }

    private (ConversionFailureKind failureKind, int httpErrorCode, Exception? failure) RunNativeConversion(
        ISettings document,
        Func<IntPtr> createConverter,
        IWkHtmlToXModule module,
        Func<int, Stream> createStreamFunc,
        CancellationToken cancellationToken)
    {
        ProcessingDocument = document;
        _warnings.Clear();
        var converter = IntPtr.Zero;
        var failureKind = ConversionFailureKind.NativeRuntimeError;
        Exception? failure = null;
        var httpErrorCode = 0;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (NativeExecutionGuard.EnterFrame())
            {
                converter = createConverter.Invoke();
            }

            RegisterEvents(converter);
            cancellationToken.ThrowIfCancellationRequested();
            bool converted;
            using (NativeExecutionGuard.EnterFrame())
            {
                converted = module.Convert(converter);
            }

            httpErrorCode = module.GetHttpErrorCode(converter);
            if (converted)
            {
                cancellationToken.ThrowIfCancellationRequested();
                (failureKind, failure) = WriteOutput(module, converter, createStreamFunc, cancellationToken);
            }
            else
            {
                failureKind = ConversionFailureKind.ConversionError;
            }
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            failureKind = ConversionFailureKind.Cancellation;
            failure = exception;
        }
        catch (Exception exception)
        {
            if (converter == IntPtr.Zero)
            {
                failureKind = exception switch
                {
                    ArgumentException or HtmlContentEmptyException or HtmlContentStreamTooLargeException => ConversionFailureKind.InvalidInput,
                    IOException => ConversionFailureKind.InputReadError,
                    _ => ConversionFailureKind.NativeRuntimeError,
                };
            }

            failure = exception;
        }
        finally
        {
            (failureKind, failure) = DestroyConverter(module, converter, failureKind, failure);
        }

        return (failureKind, httpErrorCode, failure);
    }

    private (ConversionFailureKind kind, Exception? failure) DestroyConverter(
        IWkHtmlToXModule module,
        IntPtr converter,
        ConversionFailureKind kind,
        Exception? failure)
    {
        try
        {
            if (converter != IntPtr.Zero)
            {
                using (NativeExecutionGuard.EnterFrame())
                {
                    module.DestroyConverter(converter);
                }
            }

            return (kind, failure);
        }
        catch (Exception exception)
        {
            return (kind: ConversionFailureKind.NativeRuntimeError, failure: failure is null ? exception : new AggregateException(failure, exception));
        }
        finally
        {
            // Native code can still invoke callbacks during destruction.
            ReleaseRegisteredCallbacks();
            ProcessingDocument = null;
        }
    }

    private void RecordWarning(string message)
    {
        if (_warnings.Count < 32)
        {
#if NET
            _warnings.Add(message.Length <= 1024 ? message : message[..1024]);
#else
            _warnings.Add(message.Length <= 1024 ? message : message.Substring(0, 1024));
#endif
        }
    }
}
