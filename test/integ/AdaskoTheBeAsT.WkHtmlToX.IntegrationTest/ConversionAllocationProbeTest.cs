using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.WkHtmlToX.Documents;
using AdaskoTheBeAsT.WkHtmlToX.Engine;
using AdaskoTheBeAsT.WkHtmlToX.Settings;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.WkHtmlToX.IntegrationTest;

public sealed class ConversionAllocationProbeTest
{
    private const int WarmupIterations = 3;
    private const int MeasurementIterations = 25;
    private const string ProbeHtml =
        """
        <html><body><h1>Allocation Probe</h1><p>This document exercises UTF-8 settings, reverse-interop callbacks, and native output delivery.</p></body></html>
        """;

    private readonly ITestOutputHelper _output;

    public ConversionAllocationProbeTest(ITestOutputHelper output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    [Fact]
    public async Task RepeatedPdfAndImageConversionsWithCallbacksReportAllocationsAsync()
    {
#if NETFRAMEWORK
        AppDomain.MonitoringIsEnabled = true;
#endif
        var htmlFilePath = CreateTemporaryHtmlFile();
        try
        {
            var counts = new CallbackCounts();
            await using var engine = new WkHtmlToXEngine(CreateConfiguration(counts));
            var startupWatch = Stopwatch.StartNew();
            await engine.InitializeAsync(TestContext.Current.CancellationToken);
            startupWatch.Stop();

            var pdfMetrics = await MeasureAsync(
                "pdf",
                token => ConvertPdfOnceAsync(engine, token),
                TestContext.Current.CancellationToken);

            var imageMetrics = await MeasureAsync(
                "image",
                token => ConvertImageOnceAsync(engine, htmlFilePath, token),
                TestContext.Current.CancellationToken);

            counts.Phase.Should().BePositive();
            counts.Progress.Should().BePositive();
            counts.Finished.Should().Be((WarmupIterations + MeasurementIterations) * 2);

            _output.WriteLine(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "WKHTML_PROBE runtime={0} startupMs={1:F2} callbacks(phase={2},progress={3},warn={4},err={5},fin={6})",
                    Environment.Version,
                    startupWatch.Elapsed.TotalMilliseconds,
                    counts.Phase,
                    counts.Progress,
                    counts.Warning,
                    counts.Error,
                    counts.Finished));
            _output.WriteLine(pdfMetrics);
            _output.WriteLine(imageMetrics);
        }
        finally
        {
            DeleteTemporaryFile(htmlFilePath);
        }
    }

    private static WkHtmlToXConfiguration CreateConfiguration(CallbackCounts counts) =>
        new((int)Environment.OSVersion.Platform, runtimeIdentifier: null)
        {
            PhaseChangedAction = _ => counts.IncrementPhase(),
            ProgressChangedAction = _ => counts.IncrementProgress(),
            WarningAction = _ => counts.IncrementWarning(),
            ErrorAction = _ => counts.IncrementError(),
            FinishedAction = _ => counts.IncrementFinished(),
        };

    private static async Task<long> ConvertPdfOnceAsync(WkHtmlToXEngine engine, CancellationToken token)
    {
#pragma warning disable RCS1261 // MemoryStream stays synchronous for net472 targets.
        using var output = new MemoryStream(capacity: 32768);
#pragma warning restore RCS1261
#pragma warning disable IDISP011 // Caller-owned stream borrowed only during conversion.
        var result = await engine.ConvertPdfAsync(CreatePdfDocument(), _ => output, token);
#pragma warning restore IDISP011
        result.Success.Should().BeTrue();
        output.Length.Should().BePositive();
        return output.Length;
    }

    private static async Task<long> ConvertImageOnceAsync(
        WkHtmlToXEngine engine,
        string htmlFilePath,
        CancellationToken token)
    {
#pragma warning disable RCS1261 // MemoryStream stays synchronous for net472 targets.
        using var output = new MemoryStream(capacity: 32768);
#pragma warning restore RCS1261
#pragma warning disable IDISP011 // Caller-owned stream borrowed only during conversion.
        var result = await engine.ConvertImageAsync(CreateImageDocument(htmlFilePath), _ => output, token);
#pragma warning restore IDISP011
        result.Success.Should().BeTrue();
        output.Length.Should().BePositive();
        return output.Length;
    }

    private static async Task<string> MeasureAsync(
        string mode,
        Func<CancellationToken, Task<long>> action,
        CancellationToken cancellationToken)
    {
#if NET
        ArgumentNullException.ThrowIfNull(action);
#else
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }
#endif

        long firstBytes = 0;
        var firstWatch = Stopwatch.StartNew();
        for (var i = 0; i < WarmupIterations; i++)
        {
            var length = await action(cancellationToken);
            if (i == 0)
            {
                firstWatch.Stop();
                firstBytes = length;
            }
        }

        var samples = new double[MeasurementIterations];
        long totalOutputBytes = 0;
        var allocatedBefore = GetTotalAllocatedBytes();
        for (var i = 0; i < MeasurementIterations; i++)
        {
            var itemWatch = Stopwatch.StartNew();
            totalOutputBytes += await action(cancellationToken);
            itemWatch.Stop();
            samples[i] = itemWatch.Elapsed.TotalMilliseconds;
        }

        var allocatedPerCall = (GetTotalAllocatedBytes() - allocatedBefore) / MeasurementIterations;
        Array.Sort(samples);
        var p95Index = Math.Max(0, (int)Math.Ceiling(samples.Length * 0.95) - 1);
#if NET
        var maxMs = samples[^1];
#else
        var maxMs = samples[samples.Length - 1];
#endif

        return string.Format(
            CultureInfo.InvariantCulture,
            "WKHTML_PROBE mode={0} iterations={1} firstMs={2:F3} meanMs={3:F3} p95Ms={4:F3} maxMs={5:F3} allocatedBytesPerCall={6:N0} avgOutputBytes={7:N0} firstOutputBytes={8:N0}",
            mode,
            MeasurementIterations,
            firstWatch.Elapsed.TotalMilliseconds,
            samples.Average(),
            samples[p95Index],
            maxMs,
            allocatedPerCall,
            totalOutputBytes / MeasurementIterations,
            firstBytes);
    }

    private static long GetTotalAllocatedBytes()
    {
#if NET
        return GC.GetTotalAllocatedBytes(precise: true);
#else
        return AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
#endif
    }

    private static HtmlToPdfDocument CreatePdfDocument() =>
        new()
        {
            GlobalSettings =
            {
                ColorMode = ColorMode.Color,
                Orientation = Orientation.Portrait,
                DocumentTitle = "WkHtmlToX Allocation Probe",
                DPI = 96,
            },
            ObjectSettings =
            {
                new PdfObjectSettings
                {
                    PagesCount = true,
                    HtmlContent = ProbeHtml,
                    WebSettings =
                    {
                        DefaultEncoding = "utf-8",
                    },
                    HeaderSettings =
                    {
                        FontSize = 9,
                        Right = "Page [page] of [toPage]",
                    },
                },
            },
        };

    private static HtmlToImageDocument CreateImageDocument(string htmlFilePath) =>
        new()
        {
            ImageSettings =
            {
                In = htmlFilePath,
                Out = string.Empty,
                Format = "png",
                Quality = "94",
            },
        };

    private static string CreateTemporaryHtmlFile()
    {
        var htmlFilePath = Path.Combine(Path.GetTempPath(), $"wkhtmltox-alloc-probe-{Guid.NewGuid():N}.html");
#pragma warning disable SEC0116
#pragma warning disable SCS0018
        File.WriteAllText(htmlFilePath, ProbeHtml);
#pragma warning restore SCS0018
#pragma warning restore SEC0116
        return htmlFilePath;
    }

    private static void DeleteTemporaryFile(string filePath)
    {
        if (File.Exists(filePath))
        {
#pragma warning disable SEC0116
#pragma warning disable SCS0018
            File.Delete(filePath);
#pragma warning restore SCS0018
#pragma warning restore SEC0116
        }
    }

    private sealed class CallbackCounts
    {
        private int _phase;
        private int _progress;
        private int _warning;
        private int _error;
        private int _finished;

        public int Phase => Volatile.Read(ref _phase);

        public int Progress => Volatile.Read(ref _progress);

        public int Warning => Volatile.Read(ref _warning);

        public int Error => Volatile.Read(ref _error);

        public int Finished => Volatile.Read(ref _finished);

        public void IncrementPhase() => Interlocked.Increment(ref _phase);

        public void IncrementProgress() => Interlocked.Increment(ref _progress);

        public void IncrementWarning() => Interlocked.Increment(ref _warning);

        public void IncrementError() => Interlocked.Increment(ref _error);

        public void IncrementFinished() => Interlocked.Increment(ref _finished);
    }
}
