using System;
#if NET
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
#endif
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Utils;

namespace AdaskoTheBeAsT.WkHtmlToX.Engine;

#pragma warning disable S6640 // Unsafe unmanaged function pointers are used for zero-allocation reverse-P/Invoke callbacks.
internal static class ProcessorNativeCallbacks
{
    // Process-lifetime thread-static slot table; intentionally never disposed.
    private static readonly NativeCallbackStateSlot<ProcessorCallbackState> ActiveState = new();

#if NETFRAMEWORK
    // Process-lifetime pinned delegates shared across all conversions on .NET Framework.
    private static readonly DelegatePin PinnedWarning = UnmanagedLibrary.PinDelegate(new RawStringCallback(HandleWarningFramework));
    private static readonly DelegatePin PinnedError = UnmanagedLibrary.PinDelegate(new RawStringCallback(HandleErrorFramework));
    private static readonly DelegatePin PinnedPhaseChanged = UnmanagedLibrary.PinDelegate(new VoidCallback(HandlePhaseChangedFramework));
    private static readonly DelegatePin PinnedProgressChanged = UnmanagedLibrary.PinDelegate(new IntCallback(HandleProgressChangedFramework));
    private static readonly DelegatePin PinnedFinished = UnmanagedLibrary.PinDelegate(new IntCallback(HandleFinishedFramework));
#endif

    // Cached static managed delegates for internal mock-module seams without per-conversion allocations.
    internal static StringCallback WarningManagedDelegate { get; } = DispatchManagedWarning;

    internal static StringCallback ErrorManagedDelegate { get; } = DispatchManagedError;

    internal static VoidCallback PhaseChangedManagedDelegate { get; } = DispatchPhaseChanged;

    internal static IntCallback ProgressChangedManagedDelegate { get; } = DispatchProgressChanged;

    internal static IntCallback FinishedManagedDelegate { get; } = DispatchFinished;

#if NET
    internal static unsafe IntPtr WarningPointer =>
        (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)&HandleWarningUnmanaged;

    internal static unsafe IntPtr ErrorPointer =>
        (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)&HandleErrorUnmanaged;

    internal static unsafe IntPtr PhaseChangedPointer =>
        (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, void>)&HandlePhaseChangedUnmanaged;

    internal static unsafe IntPtr ProgressChangedPointer =>
        (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, int, void>)&HandleProgressChangedUnmanaged;

    internal static unsafe IntPtr FinishedPointer =>
        (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, int, void>)&HandleFinishedUnmanaged;
#else
    internal static IntPtr WarningPointer => PinnedWarning.Ptr;

    internal static IntPtr ErrorPointer => PinnedError.Ptr;

    internal static IntPtr PhaseChangedPointer => PinnedPhaseChanged.Ptr;

    internal static IntPtr ProgressChangedPointer => PinnedProgressChanged.Ptr;

    internal static IntPtr FinishedPointer => PinnedFinished.Ptr;
#endif

    internal static NativeCallbackStateScope<ProcessorCallbackState> PushState(ProcessorCallbackState state) =>
        ActiveState.Push(state);

#if NET
#pragma warning disable CC0057, RCS1163 // Native C callback ABI requires the converter parameter.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void HandleWarningUnmanaged(IntPtr converter, IntPtr messagePointer) =>
        DispatchRawWarning(messagePointer);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void HandleErrorUnmanaged(IntPtr converter, IntPtr messagePointer) =>
        DispatchRawError(messagePointer);
#pragma warning restore CC0057, RCS1163

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void HandlePhaseChangedUnmanaged(IntPtr converter) =>
        DispatchPhaseChanged(converter);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void HandleProgressChangedUnmanaged(IntPtr converter, int progress) =>
        DispatchProgressChanged(converter, progress);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void HandleFinishedUnmanaged(IntPtr converter, int success) =>
        DispatchFinished(converter, success);
#else
#pragma warning disable CC0057 // Native C callback ABI requires the converter parameter.
    private static void HandleWarningFramework(IntPtr converter, IntPtr messagePointer) =>
        DispatchRawWarning(messagePointer);

    private static void HandleErrorFramework(IntPtr converter, IntPtr messagePointer) =>
        DispatchRawError(messagePointer);
#pragma warning restore CC0057

    private static void HandlePhaseChangedFramework(IntPtr converter) =>
        DispatchPhaseChanged(converter);

    private static void HandleProgressChangedFramework(IntPtr converter, int progress) =>
        DispatchProgressChanged(converter, progress);

    private static void HandleFinishedFramework(IntPtr converter, int success) =>
        DispatchFinished(converter, success);
#endif

    private static void DispatchRawWarning(IntPtr messagePointer) =>
        InvokeActiveCallback(
            messagePointer,
            static args => args.processor.OnWarning(Utf8Interop.PtrToString(args.payload)));

    private static void DispatchRawError(IntPtr messagePointer) =>
        InvokeActiveCallback(
            messagePointer,
            static args => args.processor.OnError(Utf8Interop.PtrToString(args.payload)));

    private static void DispatchManagedWarning(IntPtr converter, string? message) =>
        InvokeActiveCallback(
            message,
            static args => args.processor.OnWarning(args.payload));

    private static void DispatchManagedError(IntPtr converter, string? message) =>
        InvokeActiveCallback(
            message,
            static args => args.processor.OnError(args.payload));

    private static void DispatchPhaseChanged(IntPtr converter) =>
        InvokeActiveCallback(
            converter,
            static args => args.processor.OnPhaseChanged(args.payload));

    private static void DispatchProgressChanged(IntPtr converter, int progress) =>
        InvokeActiveCallback(
            (converter, progress),
            static args => args.processor.OnProgressChanged(args.payload.converter, args.payload.progress));

    private static void DispatchFinished(IntPtr converter, int success) =>
        InvokeActiveCallback(
            success,
            static args => args.processor.OnFinished(args.payload));

    private static void InvokeActiveCallback<TPayload>(
        TPayload payload,
        Action<(ProcessorBase processor, TPayload payload)> callback)
    {
        if (!ActiveState.TryGetCurrent(out var activeState)
            || activeState is null
            || activeState.Processor is not { } activeProcessor
            || !activeProcessor.TryEnterCallback(out var callbackScope))
        {
            return;
        }

#pragma warning disable IDISP007 // Callback activity scope is acquired exclusively for this callback invocation.
        using (callbackScope)
        {
            activeState.Boundary.Invoke((activeProcessor, payload), callback);
        }
#pragma warning restore IDISP007
    }
}
#pragma warning restore S6640
