using System.ComponentModel;
using FzLib.Programming;
using Xunit;

namespace FzLib.Tests.Programming;

public class NotifyPropertyChangedExtensionsTests
{
    private class ManualNotifyObject : INotifyPropertyChanged
    {
        // 该事件由 Notify() 通过反射按字段触发（见 FzLib.Programming.NotifyPropertyChangedExtensions.Raise），
        // 本类型内没有直接引发，故局部屏蔽 CS0067。
#pragma warning disable CS0067
        public event PropertyChangedEventHandler PropertyChanged;
#pragma warning restore CS0067
    }

    private sealed class BaseNotifyObject : NotifyPropertyChangedBase
    {
        private string _value;

        public string Value
        {
            get => _value;
            set => SetField(ref _value, value);
        }
    }

    private sealed class DerivedManualNotifyObject : ManualNotifyObject
    {
    }

    private sealed class AccessorNotifyObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged
        {
            add { }
            remove { }
        }
    }

    private sealed class ExtensionBasedObject : INotifyPropertyChanged
    {
        private string _name;
        private int _count;

        // 该事件由 SetValueAndNotify() 通过反射按字段触发，本类型内没有直接引发，故局部屏蔽 CS0067。
#pragma warning disable CS0067
        public event PropertyChangedEventHandler PropertyChanged;
#pragma warning restore CS0067

        public string Name
        {
            get => _name;
            set => this.SetValueAndNotify(ref _name, value);
        }

        public int Count
        {
            get => _count;
            set => this.SetValueAndNotify(ref _count, value);
        }

        public void SetNameWithExplicitNames(string value, params string[] names)
            => this.SetValueAndNotify(ref _name, value, names);

        public void SetNameWithSingleExplicitName(string value, string name)
            => this.SetValueAndNotify(ref _name, value, name);

        public void SetNameWithEmptyNames(string value)
            => this.SetValueAndNotify(ref _name, value, Array.Empty<string>());
    }

    private static List<string> RecordNames(INotifyPropertyChanged source)
    {
        var names = new List<string>();
        source.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Notify_WithSingleName_RaisesEvent()
    {
        var obj = new ManualNotifyObject();
        var names = RecordNames(obj);
        var senders = new List<object>();
        obj.PropertyChanged += (sender, _) => senders.Add(sender);

        obj.Notify("A");

        Assert.Equal(new[] { "A" }, names);
        Assert.All(senders, sender => Assert.Same(obj, sender));
    }

    [Fact]
    public void Notify_WithMultipleNames_RaisesEventsInOrder()
    {
        var obj = new ManualNotifyObject();
        var names = RecordNames(obj);

        obj.Notify("A", "B", "C");

        Assert.Equal(new[] { "A", "B", "C" }, names);
    }

    [Fact]
    public void Notify_WithoutArguments_UsesCallerMemberName()
    {
        var obj = new ManualNotifyObject();
        var names = RecordNames(obj);

        obj.Notify();

        Assert.Equal(new[] { nameof(Notify_WithoutArguments_UsesCallerMemberName) }, names);
    }

    [Fact]
    public void Notify_WithEmptyNames_RaisesNoEvents()
    {
        var obj = new ManualNotifyObject();
        var names = RecordNames(obj);

        obj.Notify(Array.Empty<string>());

        Assert.Empty(names);
    }

    [Fact]
    public void Notify_WithNoSubscribers_DoesNotThrow()
    {
        var obj = new ManualNotifyObject();

        obj.Notify("A");
        obj.Notify(Array.Empty<string>());

        Assert.True(true);
    }

    [Fact]
    public void Notify_OnDerivedType_FindsEventFieldOnBaseType()
    {
        var obj = new DerivedManualNotifyObject();
        var names = RecordNames(obj);

        obj.Notify("A");

        Assert.Equal(new[] { "A" }, names);
    }

    [Fact]
    public void Notify_OnObjectWithAccessorEvent_ThrowsBecauseThereIsNoBackingField()
    {
        var obj = new AccessorNotifyObject();

        var exception = Assert.Throws<Exception>(() => obj.Notify("A"));

        Assert.Contains("Can't find event", exception.Message);
        Assert.Contains("PropertyChanged", exception.Message);
    }

    [Fact]
    public void Notify_MultipleSubscribers_AllInvoked()
    {
        var obj = new ManualNotifyObject();
        var first = new List<string>();
        var second = new List<string>();
        obj.PropertyChanged += (_, e) => first.Add(e.PropertyName);
        obj.PropertyChanged += (_, e) => second.Add(e.PropertyName);

        obj.Notify("A");

        Assert.Equal(new[] { "A" }, first);
        Assert.Equal(new[] { "A" }, second);
    }

    [Fact]
    public void Notify_AfterAllSubscribersRemoved_DoesNotThrow()
    {
        var obj = new ManualNotifyObject();
        PropertyChangedEventHandler handler = (_, _) => { };
        obj.PropertyChanged += handler;
        obj.PropertyChanged -= handler;

        obj.Notify("A");

        Assert.True(true);
    }

    [Fact]
    public void Notify_WithNullName_RaisesEventWithNullName()
    {
        var obj = new ManualNotifyObject();
        var names = RecordNames(obj);

        obj.Notify("A", null);

        Assert.Equal(new[] { "A", null }, names);
    }

    [Fact]
    public void Notify_OnNotifyPropertyChangedBaseSubclass_FindsEventFieldOnBaseType()
    {
        var obj = new BaseNotifyObject();
        var names = RecordNames(obj);

        obj.Notify("A");

        Assert.Equal(new[] { "A" }, names);
    }

    [Fact]
    public void SetValueAndNotify_FromPropertySetter_AssignsValueAndUsesCallerMemberName()
    {
        var obj = new ExtensionBasedObject();
        var names = RecordNames(obj);

        obj.Name = "changed";

        Assert.Equal("changed", obj.Name);
        Assert.Equal(new[] { "Name" }, names);
    }

    [Fact]
    public void SetValueAndNotify_WithValueType_AssignsValueAndRaisesEvent()
    {
        var obj = new ExtensionBasedObject();
        var names = RecordNames(obj);

        obj.Count = 3;

        Assert.Equal(3, obj.Count);
        Assert.Equal(new[] { "Count" }, names);
    }

    [Fact]
    public void SetValueAndNotify_WithMultipleExplicitNames_AssignsValueAndRaisesEachName()
    {
        var obj = new ExtensionBasedObject();
        var names = RecordNames(obj);

        obj.SetNameWithExplicitNames("changed", "A", "B");

        Assert.Equal("changed", obj.Name);
        Assert.Equal(new[] { "A", "B" }, names);
    }

    [Fact]
    public void SetValueAndNotify_WithSingleExplicitName_AssignsValueAndRaisesThatName()
    {
        var obj = new ExtensionBasedObject();
        var names = RecordNames(obj);

        obj.SetNameWithSingleExplicitName("changed", "Custom");

        Assert.Equal("changed", obj.Name);
        Assert.Equal(new[] { "Custom" }, names);
    }

    [Fact]
    public void SetValueAndNotify_WithEmptyNames_AssignsValueWithoutRaising()
    {
        var obj = new ExtensionBasedObject();
        var names = RecordNames(obj);

        obj.SetNameWithEmptyNames("changed");

        Assert.Equal("changed", obj.Name);
        Assert.Empty(names);
    }

    [Fact]
    public void SetValueAndNotify_WithNoSubscribers_AssignsValueWithoutThrowing()
    {
        var obj = new ExtensionBasedObject();

        obj.Name = "changed";

        Assert.Equal("changed", obj.Name);
    }
}
