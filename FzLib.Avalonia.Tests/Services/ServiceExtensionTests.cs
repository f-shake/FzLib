using System;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Controls;
using FzLib.Avalonia.Dialogs;
using FzLib.Avalonia.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FzLib.Avalonia.Tests.Services;

public class ServiceExtensionTests
{
    [Fact]
    public void AddClipboardService_ShouldRegisterClipboardServiceAsSingleton()
    {
        ServiceCollection services = new ServiceCollection();

        services.AddClipboardService();

        ServiceDescriptor descriptor = Assert.Single(services, p => p.ServiceType == typeof(IClipboardService));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Equal(typeof(ClipboardService), descriptor.ImplementationType);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType<ClipboardService>(provider.GetRequiredService<IClipboardService>());
        Assert.Same(provider.GetRequiredService<IClipboardService>(), provider.GetRequiredService<IClipboardService>());
    }

    [Fact]
    public void AddStorageProviderService_ShouldRegisterStorageProviderServiceAsSingleton()
    {
        ServiceCollection services = new ServiceCollection();

        services.AddStorageProviderService();

        ServiceDescriptor descriptor = Assert.Single(services, p => p.ServiceType == typeof(IStorageProviderService));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Equal(typeof(StorageProviderService), descriptor.ImplementationType);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType<StorageProviderService>(provider.GetRequiredService<IStorageProviderService>());
    }

    [Fact]
    public void AddProgressOverlayService_ShouldRegisterProgressOverlayServiceAsSingleton()
    {
        ServiceCollection services = new ServiceCollection();

        services.AddProgressOverlayService();

        ServiceDescriptor descriptor = Assert.Single(services, p => p.ServiceType == typeof(IProgressOverlayService));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Equal(typeof(ProgressOverlayService), descriptor.ImplementationType);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType<ProgressOverlayService>(provider.GetRequiredService<IProgressOverlayService>());
    }

    [Fact]
    public void AddDialogService_ShouldRegisterDialogServiceAsSingleton()
    {
        ServiceCollection services = new ServiceCollection();

        services.AddDialogService();

        ServiceDescriptor descriptor = Assert.Single(services, p => p.ServiceType == typeof(IDialogService));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);

        using ServiceProvider provider = services.BuildServiceProvider();
        DialogService service = Assert.IsType<DialogService>(provider.GetRequiredService<IDialogService>());
        Assert.Null(service.DefaultOwner);
        Assert.Same(service, provider.GetRequiredService<IDialogService>());
    }

    [AvaloniaFact]
    public void AddDialogService_WithDefaultTopLevel_ShouldAssignItToEveryResolvedService()
    {
        ServiceCollection services = new ServiceCollection();
        Window owner = new Window();

        services.AddDialogService(owner);

        using ServiceProvider provider = services.BuildServiceProvider();
        DialogService service = Assert.IsType<DialogService>(provider.GetRequiredService<IDialogService>());
        Assert.Same(owner, service.DefaultOwner);
    }

    [AvaloniaFact]
    public void AddDialogService_WithKey_ShouldDeferTopLevelLookupAndUseKeyedResolution()
    {
        ServiceCollection services = new ServiceCollection();
        Window owner = new Window();
        int lookupCount = 0;

        services.AddDialogService("main", () =>
        {
            lookupCount++;
            return owner;
        });

        Assert.Equal(0, lookupCount);
        Assert.True(services[0].IsKeyedService);
        Assert.Equal("main", services[0].ServiceKey);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(0, lookupCount);

        DialogService service = Assert.IsType<DialogService>(provider.GetRequiredKeyedService<IDialogService>("main"));
        Assert.Equal(1, lookupCount);
        Assert.Same(owner, service.DefaultOwner);
        Assert.Same(service, provider.GetRequiredKeyedService<IDialogService>("main"));
        Assert.Equal(1, lookupCount);
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IDialogService>());
    }

    [Fact]
    public void AddDialogService_WithKey_WhenServicesIsNull_ShouldThrowArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
            ServiceExtension.AddDialogService(null, "key", () => null));

        Assert.Equal("services", ex.ParamName);
    }

    [Fact]
    public void AddDialogService_WithNullDefaultTopLevel_ShouldStillRegisterService()
    {
        ServiceCollection services = new ServiceCollection();

        services.AddDialogService((TopLevel)null);

        using ServiceProvider provider = services.BuildServiceProvider();
        DialogService service = Assert.IsType<DialogService>(provider.GetRequiredService<IDialogService>());
        Assert.Null(service.DefaultOwner);
    }

    [AvaloniaFact]
    public void GetMainTopLevel_ShouldMatchTheCurrentApplicationLifetime()
    {
        IApplicationLifetime lifetime = global::Avalonia.Application.Current.ApplicationLifetime;
        TopLevel expected = lifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
            ISingleViewApplicationLifetime singleView => TopLevel.GetTopLevel(singleView.MainView),
            _ => null
        };

        Assert.Same(expected, ServiceExtension.GetMainTopLevel());
    }

    [AvaloniaFact]
    public async Task GetActiveTopLevelAsync_WithNoApplicationLifetime_ShouldThrowInvalidOperationException()
    {
        Assert.Null(global::Avalonia.Application.Current.ApplicationLifetime);

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ServiceExtension.GetActiveTopLevelAsync());

        Assert.Contains("不支持的应用程序生命周期类型", ex.Message);
    }
}
