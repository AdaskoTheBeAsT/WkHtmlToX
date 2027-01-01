using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
#if NET
using System.Runtime.CompilerServices;
#endif
using System.Runtime.InteropServices;
using AdaskoTheBeAsT.Interop.Unmanaged;
using AdaskoTheBeAsT.WkHtmlToX.Engine;
using AdaskoTheBeAsT.WkHtmlToX.Loaders;
using AdaskoTheBeAsT.WkHtmlToX.Native;
using AdaskoTheBeAsT.WkHtmlToX.Utils;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.WkHtmlToX.Test.Loaders;

public sealed class NativeBindingContractTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CreateBindingFactoryShouldRejectNullLibrary(bool isWindows)
    {
        var factory = NativeLibraryBinding.CreateBindingFactory(isWindows);

        Action action = () => _ = factory(null!);

        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void WindowsNativeApiShouldUseStdCallCallingConvention()
    {
        var apiAttribute = typeof(WkHtmlToXWindowsNativeApi).GetCustomAttribute<NativeApiAttribute>();
        apiAttribute.Should().NotBeNull();
        apiAttribute.CallingConvention.Should().Be(CallingConvention.StdCall);

        AssertGeneratedCallingConvention(typeof(WkHtmlToXWindowsNativeApi), CallingConvention.StdCall);
    }

    [Fact]
    public void PosixNativeApiShouldUseCdeclCallingConvention()
    {
        var apiAttribute = typeof(WkHtmlToXPosixNativeApi).GetCustomAttribute<NativeApiAttribute>();
        apiAttribute.Should().NotBeNull();
        apiAttribute.CallingConvention.Should().Be(CallingConvention.Cdecl);

        AssertGeneratedCallingConvention(typeof(WkHtmlToXPosixNativeApi), CallingConvention.Cdecl);
    }

    [Fact]
    public void WindowsImageDestroyGlobalSettingsShouldDeclareBothDecoratedFallbacks()
    {
        var method = typeof(WkHtmlToXWindowsNativeApi)
            .GetMethod(
                nameof(WkHtmlToXWindowsNativeApi.ImageDestroyGlobalSettings),
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                binder: null,
                [typeof(nint)],
                modifiers: null);
        method.Should().NotBeNull();

        var exportAttribute = method.GetCustomAttribute<NativeExportAttribute>();
        exportAttribute.Should().NotBeNull();
        exportAttribute.Name.Should().Be("wkhtmltoimage_destroy_global_settings");
        exportAttribute.AlternateNames.Should().ContainInOrder(
            "wkhtmltoimage_destroy_global_settings@4",
            "_wkhtmltoimage_destroy_global_settings@4");
    }

    [Fact]
    public void WindowsAndPosixNativeApisShouldExposeMatchingExports()
    {
        var expectedMethodCount = typeof(IWkHtmlToXNativeApi).GetMethods().Length;
        var windowsExports = GetExportDescriptors(typeof(WkHtmlToXWindowsNativeApi));
        var posixExports = GetExportDescriptors(typeof(WkHtmlToXPosixNativeApi));

        windowsExports.Should().HaveCount(expectedMethodCount);
        posixExports.Should().BeEquivalentTo(windowsExports);
    }

    [Fact]
    public void ReverseCallbacksShouldRemainCdecl()
    {
        var callbackDelegates = new[]
        {
            typeof(StringCallback),
            typeof(VoidCallback),
            typeof(IntCallback),
#if NETFRAMEWORK
            typeof(RawStringCallback),
#endif
        };

        foreach (var delegateType in callbackDelegates)
        {
            var attribute = delegateType.GetCustomAttribute<UnmanagedFunctionPointerAttribute>();
            attribute.Should().NotBeNull();
            attribute.CallingConvention.Should().Be(CallingConvention.Cdecl);
        }

#if NET
        var unmanagedMethods = typeof(ProcessorNativeCallbacks)
            .GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
            .Select(method => method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>())
            .OfType<UnmanagedCallersOnlyAttribute>()
            .ToArray();

        unmanagedMethods.Should().HaveCount(5);
        foreach (var attribute in unmanagedMethods)
        {
            attribute.CallConvs.Should().ContainSingle(type => type == typeof(CallConvCdecl));
        }
#endif
    }

    private static (string methodName, string exportName, bool optional)[] GetExportDescriptors(Type apiType)
    {
        var methods = apiType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var descriptors = new List<(string methodName, string exportName, bool optional)>(methods.Length);
        foreach (var method in methods)
        {
            if (method.GetCustomAttribute<NativeExportAttribute>() is { } export)
            {
                descriptors.Add((methodName: method.Name, exportName: export.Name, optional: export.Optional));
            }
        }

        return descriptors
            .OrderBy(item => item.methodName, StringComparer.Ordinal)
            .ThenBy(item => item.exportName, StringComparer.Ordinal)
            .ToArray();
    }

    private static void AssertGeneratedCallingConvention(Type apiType, CallingConvention expectedConvention)
    {
        var methods = apiType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var exportAttributes = new List<NativeExportAttribute>(methods.Length);
        foreach (var method in methods)
        {
            if (method.GetCustomAttribute<NativeExportAttribute>() is { } exportAttribute)
            {
                exportAttributes.Add(exportAttribute);
            }
        }

        exportAttributes.Should().NotBeEmpty();
        foreach (var exportAttribute in exportAttributes)
        {
            exportAttribute.CallingConvention.Should().BeOneOf(default(CallingConvention), expectedConvention);
        }

#if NET
        var expectedCallConv = expectedConvention == CallingConvention.StdCall
            ? typeof(CallConvStdcall)
            : typeof(CallConvCdecl);

        var pointerFields = apiType
            .GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(field => field.FieldType.IsUnmanagedFunctionPointer)
            .ToArray();

        pointerFields.Should().HaveCount(exportAttributes.Count);
        foreach (var field in pointerFields)
        {
            field.GetModifiedFieldType()
                .GetFunctionPointerCallingConventions()
                .Should()
                .ContainSingle(type => type == expectedCallConv);
        }
#else
        var pointerFields = apiType
            .GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(field => field.Name.StartsWith("__fp_", StringComparison.Ordinal))
            .ToArray();

        pointerFields.Should().HaveCount(exportAttributes.Count);
#endif
    }
}
