using System;
using System.IO;
using System.Text;
using AdaskoTheBeAsT.WkHtmlToX.Documents;
using AdaskoTheBeAsT.WkHtmlToX.Engine;
using AdaskoTheBeAsT.WkHtmlToX.Exceptions;
using AdaskoTheBeAsT.WkHtmlToX.Settings;
using AdaskoTheBeAsT.WkHtmlToX.Utils;
using AutoFixture;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.WkHtmlToX.Test.Engine;

public partial class PdfProcessorTest
{
    public enum HtmlContentSource
    {
        String,
        ByteArray,
        Stream,
    }

#pragma warning disable MA0005
    public static TheoryData<HtmlContentSource> GetTestData() =>
    [
        HtmlContentSource.String,
        HtmlContentSource.ByteArray,
        HtmlContentSource.Stream,
    ];
#pragma warning restore MA0005

    [Fact]
    public void GetApplySettingFuncShouldReturnGlobalApplySettingWhenIsGlobalTruePassed()
    {
        // Arrange
        var intVal1 = _fixture.Create<int>();
#pragma warning disable S1854 // Unused assignments should be removed
        var intVal2 = _fixture.Create<int>();
#pragma warning restore S1854 // Unused assignments should be removed
        var name = _fixture.Create<string>();
        var value = _fixture.Create<string>();

        // ReSharper disable once ConvertToLocalFunction
        Func<IntPtr, string, string?, int> setGlobalSetting = (_, _, _) => intVal1;

        // ReSharper disable once ConvertToLocalFunction
        Func<IntPtr, string, string?, int> setObjectSetting = (_, _, _) => intVal2;

        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(setGlobalSetting);
        _module.Setup(m => m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(setObjectSetting);

        // Act
        var resultFunc = _sut.GetApplySettingFunc(useGlobal: true);
        var result = resultFunc(new IntPtr(1), name, value);

        // Assert
        using (new AssertionScope())
        {
            resultFunc.Should().NotBeNull();
            result.Should().Be(intVal1);
        }
    }

    [Fact]
    public void GetApplySettingFuncShouldReturnObjectApplySettingWhenIsGlobalFalsePassed()
    {
        // Arrange
#pragma warning disable S1854 // Unused assignments should be removed
        var intVal1 = _fixture.Create<int>();
#pragma warning restore S1854 // Unused assignments should be removed
        var intVal2 = _fixture.Create<int>();
        var name = _fixture.Create<string>();
        var value = _fixture.Create<string>();

        // ReSharper disable once ConvertToLocalFunction
        Func<IntPtr, string, string?, int> setGlobalSetting = (_, _, _) => intVal1;

        // ReSharper disable once ConvertToLocalFunction
        Func<IntPtr, string, string?, int> setObjectSetting = (_, _, _) => intVal2;

        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(setGlobalSetting);
        _module.Setup(m => m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(setObjectSetting);

        // Act
        var resultFunc = _sut.GetApplySettingFunc(useGlobal: false);
        var result = resultFunc(new IntPtr(1), name, value);

        // Assert
        using (new AssertionScope())
        {
            resultFunc.Should().NotBeNull();
            result.Should().Be(intVal2);
        }
    }

    [Fact]
    public void CreateConverterShouldThrowArgumentNullExceptionWhenNullPassed()
    {
        // Arrange
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.

        // ReSharper disable once AssignmentIsFullyDiscarded
        Action action = () => _ = _sut.CreateConverter(document: null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CreateConverterShouldInvokeCreateGlobalSettings()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        var document = new HtmlToPdfDocument();

        // Act
        var result = _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.IsAny<IntPtr>(),
                        It.IsAny<string>(),
                        It.IsAny<string?>()),
                Times.Never);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.IsAny<IntPtr>(),
                        It.IsAny<string>(),
                        It.IsAny<string?>()),
                Times.Never);
            result.converterPtr.Should().Be(converterPtr);
            result.globalSettingsPtr.Should().Be(globalSettingsPtr);
            result.objectSettingsPtrs.Should().NotBeNull();
            result.objectSettingsPtrs.Should().BeEmpty();
        }
    }

    [Fact]
    public void CreateConverterShouldSetGlobalSettings()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(
            m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        var document = new HtmlToPdfDocument();
        var documentTitle = _fixture.Create<string>();
        document.GlobalSettings.DocumentTitle = documentTitle;

        // Act
        var result = _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.Is<IntPtr>(v => v == globalSettingsPtr),
                        It.Is<string>(v => v == nameof(documentTitle)),
                        It.Is<string?>(v => v == documentTitle)),
                Times.Once);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.IsAny<IntPtr>(),
                        It.IsAny<string>(),
                        It.IsAny<string?>()),
                Times.Never);
            result.converterPtr.Should().Be(converterPtr);
            result.globalSettingsPtr.Should().Be(globalSettingsPtr);
            result.objectSettingsPtrs.Should().NotBeNull();
            result.objectSettingsPtrs.Should().BeEmpty();
        }
    }

#pragma warning disable MA0051 // Method is too long
    [Fact]
    public void CreateConverterShouldSetObjectSettings()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(
            m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m =>
                m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        var document = new HtmlToPdfDocument();
        var documentTitle = _fixture.Create<string>();
        var captionText = _fixture.Create<string>();
        document.GlobalSettings.DocumentTitle = documentTitle;
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        document.ObjectSettings.Add(item: null);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.
        document.ObjectSettings.Add(
            new PdfObjectSettings
            {
                CaptionText = captionText,
                HtmlContent = "<html><head><title>title</title></head><body></body></html>",
            });

        // Act
        var result = _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.Is<IntPtr>(v => v == globalSettingsPtr),
                        It.Is<string>(v => v == nameof(documentTitle)),
                        It.Is<string?>(v => v == documentTitle)),
                Times.Once);
            _module.Verify(m => m.CreateObjectSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.Is<IntPtr>(v => v == objectSettingsPtr),
                        It.Is<string>(v => v == "toc.captionText"),
                        It.Is<string?>(v => v == captionText)),
                Times.Once);
            result.converterPtr.Should().Be(converterPtr);
            result.globalSettingsPtr.Should().Be(globalSettingsPtr);
            result.objectSettingsPtrs.Should().NotBeNull();
            result.objectSettingsPtrs.Should().ContainSingle();
            result.objectSettingsPtrs.Should().HaveElementAt(0, objectSettingsPtr);
        }
    }
#pragma warning restore MA0051 // Method is too long

    [Fact]
    public void CreateConverterShouldDestroyGlobalSettingsWhenApplyingGlobalSettingsThrows()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var expectedException = new InvalidOperationException();
        _module.Setup(m => m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Throws(expectedException);
        _module.Setup(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()));

        var document = new HtmlToPdfDocument();
        document.GlobalSettings.DocumentTitle = _fixture.Create<string>();

        // Act
        Action action = () => _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            action.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(expectedException);
            _module.Verify(m => m.DestroyGlobalSetting(globalSettingsPtr), Times.Once);
            _module.Verify(m => m.CreateConverter(It.IsAny<IntPtr>()), Times.Never);
        }
    }

    [Fact]
    public void CreateConverterShouldDestroyGlobalSettingsWhenConverterPointerIsZero()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(IntPtr.Zero);
        _module.Setup(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()));

        var document = new HtmlToPdfDocument();

        // Act
        Action action = () => _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            action.Should().Throw<ArgumentException>();
            _module.Verify(m => m.DestroyGlobalSetting(globalSettingsPtr), Times.Once);
        }
    }

    [Fact]
    public void CreateConverterShouldDestroyConverterAndObjectSettingsWhenApplyingObjectSettingsThrows()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var expectedException = new InvalidOperationException();
        _module.Setup(m => m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m => m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(m => m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Throws(expectedException);
        _module.Setup(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));

        var document = new HtmlToPdfDocument();
        document.ObjectSettings.Add(
            new PdfObjectSettings
            {
                CaptionText = _fixture.Create<string>(),
                HtmlContent = "<html><head><title>title</title></head><body></body></html>",
            });

        // Act
        Action action = () => _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            action.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(expectedException);
            _module.Verify(m => m.DestroyObjectSetting(objectSettingsPtr), Times.Once);
            _module.Verify(m => m.DestroyConverter(converterPtr), Times.Once);
            _module.Verify(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()), Times.Never);
        }
    }

    [Fact]
    public void CreateConverterShouldDestroyConverterAndObjectSettingsWhenAddingContentThrows()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m => m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(m => m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));

        var document = new HtmlToPdfDocument();
        document.ObjectSettings.Add(new PdfObjectSettings());

        // Act
        Action action = () => _sut.CreateConverter(document, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            action.Should().Throw<HtmlContentEmptyException>();
            _module.Verify(m => m.DestroyObjectSetting(objectSettingsPtr), Times.Once);
            _module.Verify(m => m.DestroyConverter(converterPtr), Times.Once);
            _module.Verify(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()), Times.Never);
        }
    }

    [Fact]
    public void ConvertImplShouldThrowExceptionWhenObjectSettingsListEmpty()
    {
        // Arrange
        var document = new HtmlToPdfDocument();
        Action action = () => _sut.Convert(document, _ => Stream.Null);

        // Act and Assert
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ConvertImplShouldThrowExceptionWhenConverterPointerIsZero()
    {
        // Arrange
        var document = new HtmlToPdfDocument();
        document.ObjectSettings.Add(new PdfObjectSettings());
        _module.Setup(m => m.Initialize(It.IsAny<int>()))
            .Returns(0);

        Action action = () => _sut.Convert(document, _ => Stream.Null);

        // Act and Assert
        action.Should().Throw<ArgumentException>();
    }

#pragma warning disable MA0051 // Method is too long
    [Theory]
    [MemberData(nameof(GetTestData))]
    public void ConvertImplShouldReturnStreamWhenConverted(
        HtmlContentSource htmlContentSource)
    {
        // Arrange
        const string htmlContent = "<html><head><title>title</title></head><body></body></html>";
        var htmlContentByteArray = Encoding.UTF8.GetBytes(htmlContent);
        using var htmlContentStream = htmlContentSource == HtmlContentSource.Stream
            ? new MemoryStream(htmlContentByteArray)
            : null;
        using var memoryStream = new MemoryStream();
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.Initialize(It.IsAny<int>()))
            .Returns(1);
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(
            m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.Convert(It.IsAny<IntPtr>()))
            .Returns(value: true);
        _module.Setup(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()));
        _module.Setup(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));
        _module.Setup(m =>
                m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()));
        var document = new HtmlToPdfDocument();
        var documentTitle = _fixture.Create<string>();
        var captionText = _fixture.Create<string>();
        document.GlobalSettings.DocumentTitle = documentTitle;
        document.ObjectSettings.Add(
            new PdfObjectSettings
            {
                CaptionText = captionText,
                HtmlContent = htmlContentSource == HtmlContentSource.String ? htmlContent : null,
                HtmlContentByteArray = htmlContentSource == HtmlContentSource.ByteArray ? htmlContentByteArray : null,
                HtmlContentStream = htmlContentStream,
            });

        // Act
        // ReSharper disable once AccessToDisposedClosure
#pragma warning disable IDISP011
        var result = _sut.Convert(document, _ => memoryStream);
#pragma warning restore IDISP011

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.Is<IntPtr>(v => v == globalSettingsPtr),
                        It.Is<string>(v => v == nameof(documentTitle)),
                        It.Is<string?>(v => v == documentTitle)),
                Times.Once);
            _module.Verify(m => m.CreateObjectSettings(), Times.Once);
            _module.Verify(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()), Times.Once);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.Is<IntPtr>(v => v == objectSettingsPtr),
                        It.Is<string>(v => v == "toc.captionText"),
                        It.Is<string?>(v => v == captionText)),
                Times.Once);
            _module.Verify(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyConverter(It.IsAny<IntPtr>()), Times.Once);
            result.Should().BeTrue();
        }
    }
#pragma warning restore MA0051 // Method is too long

    [Fact]
    public void AddContentShouldThrowExceptionWhenNullPdfObjectSettingsPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.AddContent(converterPtr, objectSettingsPtr, pdfObjectSettings: null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddContentShouldThrowExceptionWhenAllHtmlContentNullPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var pdfObjectSettings = _fixture.Build<PdfObjectSettings>()
            .Without(s => s.HtmlContent)
            .Without(s => s.HtmlContentByteArray)
            .Without(s => s.HtmlContentStream)
            .Without(s => s.Page)
            .Without(s => s.Xsl)
            .Create();

        Action action = () => _sut.AddContent(converterPtr, objectSettingsPtr, pdfObjectSettings, TestContext.Current.CancellationToken);

        // Act and Assert
        action.Should().Throw<HtmlContentEmptyException>();
    }

    [Fact]
    public void AddContentStringShouldThrowExceptionWhenNullPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());

#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.AddContentString(converterPtr, objectSettingsPtr, pdfObjectSettings: null);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddContentStringShouldThrowExceptionWhenHtmlContentNullPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var pdfObjectSettings = _fixture.Build<PdfObjectSettings>()
            .Without(s => s.HtmlContent)
            .Without(s => s.HtmlContentByteArray)
            .Without(s => s.HtmlContentStream)
            .Create();

        Action action = () => _sut.AddContentString(converterPtr, objectSettingsPtr, pdfObjectSettings);

        // Act and Assert
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddContentByteArrayShouldAppendNullTerminatorWhenMissing()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var htmlContentByteArray = Encoding.UTF8.GetBytes("<html><body>test</body></html>");
        byte[]? received = null;
        _module.Setup(
                m =>
                    m.AddObject(It.IsAny<IntPtr>(), It.IsAny<IntPtr>(), It.IsAny<byte[]>()))
            .Callback<IntPtr, IntPtr, byte[]>((_, _, data) => received = data);

        // Act
        _sut.AddContentByteArray(converterPtr, objectSettingsPtr, htmlContentByteArray);

        // Assert
        using (new AssertionScope())
        {
            received.Should().NotBeNull();
            received.Should().NotBeSameAs(htmlContentByteArray);
            received.Should().HaveCount(htmlContentByteArray.Length + 1);
#if NET
            received[^1].Should().Be(byte.MinValue);
#else
            received[received.Length - 1].Should().Be(byte.MinValue);
#endif
            for (var i = 0; i < htmlContentByteArray.Length; i++)
            {
                received[i].Should().Be(htmlContentByteArray[i]);
            }
        }
    }

    [Fact]
    public void AddContentByteArrayShouldReuseBufferWhenAlreadyNullTerminated()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var htmlContentByteArray = new byte[]
        {
            1, 2, 3, byte.MinValue,
        };
        byte[]? received = null;
        _module.Setup(
                m =>
                    m.AddObject(It.IsAny<IntPtr>(), It.IsAny<IntPtr>(), It.IsAny<byte[]>()))
            .Callback<IntPtr, IntPtr, byte[]>((_, _, data) => received = data);

        // Act
        _sut.AddContentByteArray(converterPtr, objectSettingsPtr, htmlContentByteArray);

        // Assert
        received.Should().BeSameAs(htmlContentByteArray);
    }

    [Fact]
    public void AddContentStreamShouldThrowExceptionWhenNullPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());

#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.AddContentStream(converterPtr, objectSettingsPtr, htmlContentStream: null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddContentStreamShouldNotThrowExceptionWhenProperStreamPassed()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        const string html =
            """
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <title>title</title>
            <link rel="stylesheet" href="style.css">
            <script src="script.js"></script>
            </head>
            <body>
            <!-- page content -->
            </body>
            </html>
            """;
        using var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(html));

#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.

        // ReSharper disable once AccessToDisposedClosure
        Action action = () => _sut.AddContentStream(converterPtr, objectSettingsPtr, memoryStream, TestContext.Current.CancellationToken);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().NotThrow();
    }

    [Fact]
    public void AddContentStreamShouldReadFromCurrentPositionWithChunkedReads()
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var prefix = Encoding.UTF8.GetBytes("unused:");
        var html = Encoding.UTF8.GetBytes("<html><body>test</body></html>");
        var buffer = new byte[prefix.Length + html.Length];
        Array.Copy(prefix, 0, buffer, 0, prefix.Length);
        Array.Copy(html, 0, buffer, prefix.Length, html.Length);

        using var stream = new ChunkedMemoryStream(buffer, chunkSize: 3, initialPosition: prefix.Length);
        byte[]? received = null;
        _module.Setup(
                m =>
                    m.AddObject(It.IsAny<IntPtr>(), It.IsAny<IntPtr>(), It.IsAny<byte[]>()))
            .Callback<IntPtr, IntPtr, byte[]>((_, _, data) => received = data);

        // Act
        _sut.AddContentStream(converterPtr, objectSettingsPtr, stream, TestContext.Current.CancellationToken);

        // Assert
        using (new AssertionScope())
        {
            received.Should().NotBeNull();
            received.Should().HaveCountGreaterThanOrEqualTo(html.Length + 1);
            for (var i = 0; i < html.Length; i++)
            {
                received[i].Should().Be(html[i]);
            }

            received[html.Length].Should().Be(byte.MinValue);
        }
    }

    [Theory]
    [InlineData((long)int.MaxValue)]
    [InlineData(int.MaxValue + 1L)]
    public void AddContentStreamShouldThrowExceptionWhenTooLargeStreamPassed(
        long streamLength)
    {
        // Arrange
        var converterPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var streamMock = new Mock<Stream>(MockBehavior.Strict);
        streamMock.SetupGet(s => s.CanRead).Returns(value: true);
        streamMock.SetupGet(s => s.CanSeek).Returns(value: true);
        streamMock.SetupGet(s => s.Length)
            .Returns(streamLength);
        streamMock.SetupGet(s => s.Position)
            .Returns(0L);

#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.AddContentStream(converterPtr, objectSettingsPtr, streamMock.Object, TestContext.Current.CancellationToken);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<HtmlContentStreamTooLargeException>();
    }

    [Fact]
    public void ConvertShouldThrowExceptionWhenNullDocumentPassed()
    {
        // Arrange
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.Convert(document: null, _ => Stream.Null);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ConvertShouldThrowExceptionWhenNullCreateStreamPassed()
    {
        // Arrange
        var document = new HtmlToPdfDocument();
        document.ObjectSettings.Add(new PdfObjectSettings());
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        Action action = () => _sut.Convert(document, createStreamFunc: null);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.

        // Act and Assert
        action.Should().Throw<ArgumentNullException>();
    }

#pragma warning disable MA0051 // Method is too long
    [Fact]
    public void ConvertShouldReturnNullStreamWhenNotConverted()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.Initialize(It.IsAny<int>()))
            .Returns(1);
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(
            m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.Convert(It.IsAny<IntPtr>()))
            .Returns(value: false);
        _module.Setup(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()));
        _module.Setup(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));
        _module.Setup(m =>
                m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()));
        var document = new HtmlToPdfDocument();
        var documentTitle = _fixture.Create<string>();
        var captionText = _fixture.Create<string>();
        document.GlobalSettings.DocumentTitle = documentTitle;
        document.ObjectSettings.Add(
            new PdfObjectSettings
            {
                CaptionText = captionText,
                HtmlContent = "<html><head><title>title</title></head><body></body></html>",
            });

        // Act
        var result = _sut.Convert(document, _ => Stream.Null);

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.Is<IntPtr>(v => v == globalSettingsPtr),
                        It.Is<string>(v => v == nameof(documentTitle)),
                        It.Is<string?>(v => v == documentTitle)),
                Times.Once);
            _module.Verify(m => m.CreateObjectSettings(), Times.Once);
            _module.Verify(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()), Times.Never);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.Is<IntPtr>(v => v == objectSettingsPtr),
                        It.Is<string>(v => v == "toc.captionText"),
                        It.Is<string?>(v => v == captionText)),
                Times.Once);
            _module.Verify(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyConverter(It.IsAny<IntPtr>()), Times.Once);
            result.Should().BeFalse();
        }
    }
#pragma warning restore MA0051 // Method is too long

#pragma warning disable MA0051 // Method is too long
    [Fact]
    public void ConvertShouldReturnStreamWhenConverted()
    {
        // Arrange
        using var memoryStream = new MemoryStream();
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.Initialize(It.IsAny<int>()))
            .Returns(1);
        _module.Setup(m =>
                m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m =>
                m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(
            m =>
                m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.Convert(It.IsAny<IntPtr>()))
            .Returns(value: true);
        _module.Setup(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()));
        _module.Setup(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));
        _module.Setup(m =>
                m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(
            m =>
                m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()));
        var document = new HtmlToPdfDocument();
        var documentTitle = _fixture.Create<string>();
        var captionText = _fixture.Create<string>();
        document.GlobalSettings.DocumentTitle = documentTitle;
        document.ObjectSettings.Add(
            new PdfObjectSettings
            {
                CaptionText = captionText,
                HtmlContent = "<html><head><title>title</title></head><body></body></html>",
            });

        // Act
        // ReSharper disable once AccessToDisposedClosure
#pragma warning disable IDISP011
        var result = _sut.Convert(document, _ => memoryStream);
#pragma warning restore IDISP011

        // Assert
        using (new AssertionScope())
        {
            _module.Verify(m => m.CreateGlobalSettings(), Times.Once);
            _module.Verify(
                m =>
                    m.SetGlobalSetting(
                        It.Is<IntPtr>(v => v == globalSettingsPtr),
                        It.Is<string>(v => v == nameof(documentTitle)),
                        It.Is<string?>(v => v == documentTitle)),
                Times.Once);
            _module.Verify(m => m.CreateObjectSettings(), Times.Once);
            _module.Verify(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()), Times.Once);
            _module.Verify(
                m =>
                    m.SetObjectSetting(
                        It.Is<IntPtr>(v => v == objectSettingsPtr),
                        It.Is<string>(v => v == "toc.captionText"),
                        It.Is<string?>(v => v == captionText)),
                Times.Once);
            _module.Verify(m => m.DestroyObjectSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyGlobalSetting(It.IsAny<IntPtr>()), Times.Never);
            _module.Verify(m => m.DestroyConverter(It.IsAny<IntPtr>()), Times.Once);
            result.Should().BeTrue();
        }
    }
#pragma warning restore MA0051 // Method is too long

    [Fact]
    public void ConvertShouldReleaseRegisteredCallbacksAfterConverterTeardown()
    {
        // Arrange
        var globalSettingsPtr = new IntPtr(_fixture.Create<int>());
        var objectSettingsPtr = new IntPtr(_fixture.Create<int>());
        var converterPtr = new IntPtr(_fixture.Create<int>());
        _module.Setup(m => m.CreateGlobalSettings())
            .Returns(globalSettingsPtr);
        _module.Setup(m => m.CreateConverter(It.IsAny<IntPtr>()))
            .Returns(converterPtr);
        _module.Setup(m => m.SetGlobalSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.CreateObjectSettings())
            .Returns(objectSettingsPtr);
        _module.Setup(m => m.SetObjectSetting(It.IsAny<IntPtr>(), It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(1);
        _module.Setup(m => m.SetErrorCallback(It.IsAny<IntPtr>(), It.IsAny<StringCallback>()));
        _module.Setup(m => m.Convert(It.IsAny<IntPtr>()))
            .Returns(value: true);
        _module.Setup(m => m.GetOutput(It.IsAny<IntPtr>(), It.IsAny<Func<int, Stream>>()));
        _module.Setup(m => m.DestroyConverter(It.IsAny<IntPtr>()));

        var configuration = new WkHtmlToXConfiguration((int)Environment.OSVersion.Platform, runtimeIdentifier: null)
        {
            ErrorAction = _ => { },
        };

        var sut = new PdfProcessor(configuration, _module.Object);
        var document = new HtmlToPdfDocument();
        document.ObjectSettings.Add(new PdfObjectSettings { HtmlContent = "<html><body>test</body></html>" });

        // Act
        var result = sut.Convert(document, _ => Stream.Null);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            sut.HasRegisteredCallbacks.Should().BeFalse();
        }
    }

    private sealed class ChunkedMemoryStream
        : MemoryStream
    {
        private readonly int _chunkSize;

        public ChunkedMemoryStream(
            byte[] buffer,
            int chunkSize,
            int initialPosition = 0)
            : base(buffer)
        {
            _chunkSize = chunkSize > 0 ? chunkSize : 1;
            Position = initialPosition;
        }

        public override int Read(
            byte[] buffer,
            int offset,
            int count)
        {
            return base.Read(buffer, offset, Math.Min(count, _chunkSize));
        }
    }
}
