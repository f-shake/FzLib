using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.DependencyInjection;
using Xunit;

namespace FzLib.Avalonia.Tests.DependencyInjection;

[CollectionDefinition("ViewModelInjectionTests", DisableParallelization = true)]
public sealed class ViewModelInjectionTestCollectionDefinition
{
}

[Collection("ViewModelInjectionTests")]
public class ViewModelInjectionTests : IDisposable
{
    private static readonly FieldInfo ServiceProviderField =
        typeof(ViewModelInjection).GetField("serviceProvider", BindingFlags.NonPublic | BindingFlags.Static);

    private readonly object previousServiceProvider;

    public ViewModelInjectionTests()
    {
        Assert.NotNull(ServiceProviderField);
        previousServiceProvider = ServiceProviderField.GetValue(null);
    }

    public void Dispose()
    {
        ServiceProviderField.SetValue(null, previousServiceProvider);
    }

    public sealed class SampleViewModel
    {
    }

    public sealed class OtherViewModel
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
    public void Register_Null_Should_Throw_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ViewModelInjection.Register(null));
    }

    [Fact]
    public void Register_Should_Set_ServiceProvider()
    {
        var provider = new StubServiceProvider(_ => null);
        ViewModelInjection.Register(provider);
        Assert.Same(provider, ViewModelInjection.ServiceProvider);
    }

    [AvaloniaFact]
    public void SetViewModelType_Should_Resolve_ViewModel_And_Set_DataContext()
    {
        var viewModel = new SampleViewModel();
        var provider = new StubServiceProvider(type => type == typeof(SampleViewModel) ? viewModel : null);
        ViewModelInjection.Register(provider);

        var control = new Border();
        ViewModelInjection.SetViewModelType(control, typeof(SampleViewModel));

        Assert.Same(viewModel, control.DataContext);
        Assert.Equal(typeof(SampleViewModel), ViewModelInjection.GetViewModelType(control));
        Assert.Same(provider, ViewModelInjection.ServiceProvider);
    }

    [AvaloniaFact]
    public void GetViewModelType_Without_Set_Should_Return_Null()
    {
        var control = new Border();
        Assert.Null(ViewModelInjection.GetViewModelType(control));
    }

    [AvaloniaFact]
    public void SetViewModelType_With_Unregistered_ViewModel_Should_Throw()
    {
        var provider = new StubServiceProvider(_ => null);
        ViewModelInjection.Register(provider);

        var control = new Border();
        Assert.Throws<InvalidOperationException>(() =>
            ViewModelInjection.SetViewModelType(control, typeof(OtherViewModel)));
    }

    [AvaloniaFact]
    public void SetViewModelType_Without_Register_Should_Throw_ArgumentNullException()
    {
        var field = typeof(ViewModelInjection).GetField("serviceProvider", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        var previous = field.GetValue(null);
        try
        {
            field.SetValue(null, null);
            var control = new Border();
            Assert.Throws<ArgumentNullException>(() =>
                ViewModelInjection.SetViewModelType(control, typeof(SampleViewModel)));
        }
        finally
        {
            field.SetValue(null, previous);
        }
    }

    [Fact]
    public void SetViewModelType_To_Null_Should_Not_Throw()
    {
        var provider = new StubServiceProvider(_ => new SampleViewModel());
        ViewModelInjection.Register(provider);

        var control = new Border();
        ViewModelInjection.SetViewModelType(control, null);
        Assert.Null(ViewModelInjection.GetViewModelType(control));
        Assert.Null(control.DataContext);
    }
}
