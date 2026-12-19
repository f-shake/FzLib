using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FzLib.Avalonia.Tests.DependencyInjection;

[Collection("AvaloniaConverters")]
public class DependencyInjectionExtensionTests
{
    public sealed class SampleView : Control
    {
    }

    public sealed class SampleViewModel
    {
    }

    private sealed class StubServiceProvider : IServiceProvider
    {
        private readonly Func<Type, object> resolver;

        public StubServiceProvider(Func<Type, object> resolver)
        {
            this.resolver = resolver;
        }

        public object GetService(Type serviceType)
        {
            return resolver(serviceType);
        }
    }

    [Fact]
    public void AddViewAndViewModel_Default_Lifetime_Should_Register_Transient_Vm_And_View()
    {
        var services = new ServiceCollection();
        services.AddViewAndViewModel<SampleView, SampleViewModel>();

        Assert.Equal(2, services.Count);
        var viewModel = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleViewModel));
        Assert.Equal(ServiceLifetime.Transient, viewModel.Lifetime);
        Assert.Equal(typeof(SampleViewModel), viewModel.ImplementationType);
        Assert.Null(viewModel.ImplementationFactory);

        var view = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleView));
        Assert.Equal(ServiceLifetime.Transient, view.Lifetime);
        Assert.Null(view.ImplementationType);
        Assert.NotNull(view.ImplementationFactory);
    }

    [Fact]
    public void AddViewAndViewModel_Singleton_Should_Register_Singleton_Vm_And_View()
    {
        var services = new ServiceCollection();
        services.AddViewAndViewModel<SampleView, SampleViewModel>(ServiceLifetime.Singleton);

        Assert.Equal(2, services.Count);
        Assert.Equal(ServiceLifetime.Singleton,
            Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleViewModel)).Lifetime);
        Assert.Equal(ServiceLifetime.Singleton,
            Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleView)).Lifetime);
    }

    [AvaloniaFact]
    public void AddViewAndViewModel_Transient_View_Factory_Should_Create_New_View_With_DataContext()
    {
        var services = new ServiceCollection();
        services.AddViewAndViewModel<SampleView, SampleViewModel>(ServiceLifetime.Transient);
        var viewDescriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleView));

        var first = new SampleViewModel();
        var second = new SampleViewModel();
        var queue = new Queue<object>(new object[] { first, second });
        var provider = new StubServiceProvider(type =>
            type == typeof(SampleViewModel) ? queue.Dequeue() : null);

        var view1 = Assert.IsType<SampleView>(viewDescriptor.ImplementationFactory(provider));
        var view2 = Assert.IsType<SampleView>(viewDescriptor.ImplementationFactory(provider));

        Assert.Same(first, view1.DataContext);
        Assert.Same(second, view2.DataContext);
        Assert.NotSame(view1, view2);
    }

    [AvaloniaFact]
    public void AddViewAndViewModel_Singleton_View_Factory_Should_Use_Resolved_ViewModel()
    {
        var services = new ServiceCollection();
        services.AddViewAndViewModel<SampleView, SampleViewModel>(ServiceLifetime.Singleton);
        var viewDescriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(SampleView));

        var viewModel = new SampleViewModel();
        var provider = new StubServiceProvider(type => type == typeof(SampleViewModel) ? viewModel : null);

        var view = Assert.IsType<SampleView>(viewDescriptor.ImplementationFactory(provider));
        Assert.Same(viewModel, view.DataContext);
    }

    [Fact]
    public void AddViewAndViewModel_Unsupported_Lifetime_Should_Throw_And_Not_Register()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            services.AddViewAndViewModel<SampleView, SampleViewModel>(ServiceLifetime.Scoped));
        Assert.Empty(services);
    }

    [Fact]
    public void AddViewAndViewModel_Unknown_Lifetime_Value_Should_Throw()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            services.AddViewAndViewModel<SampleView, SampleViewModel>((ServiceLifetime)999));
        Assert.Empty(services);
    }
}
