using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Interop.Execution;
using AdaskoTheBeAsT.WkHtmlToX.Documents;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

public sealed partial class WkHtmlToXEngine
{
    private readonly WkHtmlToXRequestOptions _requestOptions;

    private static void ReleaseLeases(
        ExecutionBudgetLease? inputLease,
        ExecutionBudgetLease slotLease,
        ExecutionPipelineLease pipelineLease)
    {
#pragma warning disable IDISP007 // Leases created in AdmitAsync transfer ownership to this shared cleanup helper.
        inputLease?.Dispose();
        slotLease.Dispose();
        pipelineLease.Dispose();
#pragma warning restore IDISP007
    }

    private static async Task<ConversionResult> DeliverOutputAsync(
        byte[] output,
        Func<int, Stream> destination,
        ConversionResult result,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
#pragma warning disable IDISP001 // The destination is borrowed; ownership stays with the caller.
            var stream = destination.Invoke(output.Length);
#pragma warning restore IDISP001
            if (stream is not { CanWrite: true })
            {
                throw new ArgumentException("The destination factory must return a writable stream.");
            }

#if NET
            await stream.WriteAsync(output.AsMemory(), cancellationToken).ConfigureAwait(false);
#else
            await stream.WriteAsync(output, 0, output.Length, cancellationToken).ConfigureAwait(false);
#endif
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new ConversionResult(
                ConversionFailureKind.OutputWriteError,
                result.HttpErrorCode,
                exception,
                result.CallbackException,
                result.Warnings);
        }
    }

    private Task<ConversionResult> AdmitAsync<T>(
        Func<Action<long>, T> snapshot,
        Func<T, Func<int, Stream>, CancellationToken, Task<ConversionResult>> convert,
        Func<int, Stream> destination,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<ConversionResult>(cancellationToken);
        }

        if (!_pipeline.TryEnter(out var pipelineLease))
        {
            return Task.FromException<ConversionResult>(new ObjectDisposedException(nameof(WkHtmlToXEngine)));
        }

        if (!_requestGate.TryAcquireSlot(out var slotLease))
        {
            pipelineLease.Dispose();
            return Task.FromResult(new ConversionResult(ConversionFailureKind.Overloaded));
        }

        ExecutionBudgetLease? inputLease = null;
        T request;
        try
        {
#if NET
            ArgumentNullException.ThrowIfNull(destination);
#else
            if (destination is null)
            {
                throw new ArgumentNullException(nameof(destination));
            }
#endif

            // Capture before returning to the caller, not when the native queue is read.
            request = snapshot.Invoke(bytes =>
            {
                if (!_requestGate.TryReserveBytes(bytes, out inputLease))
                {
                    throw new InputLimitException();
                }
            });
        }
        catch (InputLimitException)
        {
            ReleaseLeases(inputLease, slotLease, pipelineLease);
            return Task.FromResult(new ConversionResult(ConversionFailureKind.ResourceLimit));
        }
        catch (ArgumentException exception)
        {
            ReleaseLeases(inputLease, slotLease, pipelineLease);
            return Task.FromResult(new ConversionResult(ConversionFailureKind.InvalidInput, exception: exception));
        }
        catch
        {
            ReleaseLeases(inputLease, slotLease, pipelineLease);
            throw;
        }

        return RunRequestAsync(request, inputLease, slotLease, pipelineLease, convert, destination, cancellationToken);
    }

    private async Task<ConversionResult> RunRequestAsync<T>(
        T request,
        ExecutionBudgetLease? inputLease,
        ExecutionBudgetLease slotLease,
        ExecutionPipelineLease pipelineLease,
        Func<T, Func<int, Stream>, CancellationToken, Task<ConversionResult>> convert,
        Func<int, Stream> destination,
        CancellationToken cancellationToken)
    {
        try
        {
            var reservedInputBytes = inputLease?.ReservedBytes ?? 0;

            // Even synchronous stream implementations and factories run off the native thread.
            return await Task.Run(
                () => ProcessRequestAsync(request, reservedInputBytes, convert, destination, cancellationToken),
                CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            ReleaseLeases(inputLease, slotLease, pipelineLease);
        }
    }

    private async Task<ConversionResult> ProcessRequestAsync<T>(
        T request,
        long reservedInputBytes,
        Func<T, Func<int, Stream>, CancellationToken, Task<ConversionResult>> convert,
        Func<int, Stream> destination,
        CancellationToken cancellationToken)
    {
        _pipeline.ThrowIfPendingCancellationRequested();
        if (request is HtmlToPdfDocument pdf)
        {
            try
            {
                await RequestSnapshot.ReadStreamsAsync(
                    pdf,
                    reservedInputBytes,
                    _pipeline.ThrowIfPendingCancellationRequested,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || _pipeline.IsPendingCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                return new ConversionResult(ConversionFailureKind.InputReadError, exception: exception);
            }
        }

        _pipeline.ThrowIfPendingCancellationRequested();
        using var buffer = new BufferedOutput(_outputGate);
        var result = await convert.Invoke(request, buffer.Create, cancellationToken).ConfigureAwait(false);
        if (result.Exception is OutputLimitException)
        {
            return new ConversionResult(ConversionFailureKind.ResourceLimit, result.HttpErrorCode, warnings: result.Warnings);
        }

        if (buffer.Bytes is null || (result.FailureKind != ConversionFailureKind.None && result.FailureKind != ConversionFailureKind.CallbackError))
        {
            return result;
        }

        return await DeliverOutputAsync(buffer.Bytes, destination, result, cancellationToken).ConfigureAwait(false);
    }

#pragma warning disable S3871 // Private signal translated to a public structured resource-limit result.
    private sealed class InputLimitException() : Exception("The managed input budget was exceeded.");

    private sealed class OutputLimitException() : Exception("The managed output budget was exceeded.");
#pragma warning restore S3871

    private sealed class BufferedOutput(ExecutionBudgetGate outputGate) : IDisposable
    {
#if NET
        private readonly Lock _syncRoot = new();
#else
        private readonly object _syncRoot = new();
#endif
        private MemoryStream? _stream;
        private ExecutionBudgetLease? _lease;

        internal byte[]? Bytes { get; private set; }

        public void Dispose()
        {
            lock (_syncRoot)
            {
                _stream?.Dispose();
                _stream = null;
                Bytes = null;
                _lease?.Dispose();
                _lease = null;
            }
        }

        internal MemoryStream Create(int length)
        {
            if (length < 0)
            {
                throw new OutputLimitException();
            }

            lock (_syncRoot)
            {
                if (_stream is not null || !outputGate.TryReserveBytes(length, out var lease))
                {
                    throw new OutputLimitException();
                }

                try
                {
                    Bytes = new byte[length];
#pragma warning disable IDISP003 // A repeated factory invocation is rejected above.
                    _stream = new MemoryStream(Bytes, writable: true);
#pragma warning restore IDISP003
                    _lease = lease;
                    return _stream;
                }
                catch
                {
                    Bytes = null;
                    lease.Dispose();
                    throw;
                }
            }
        }
    }
}
