using System.ComponentModel;
using FzLib.Programming;
using Xunit;

namespace FzLib.Tests.Programming;

public class NotifyPropertyChangedBaseTests
{
    private sealed class SampleObject : NotifyPropertyChangedBase
    {
        private string _name = "init";
        private int _number;
        private int? _nullableNumber;

        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        public int Number
        {
            get => _number;
            set => SetField(ref _number, value);
        }

        public int? NullableNumber
        {
            get => _nullableNumber;
            set => SetField(ref _nullableNumber, value);
        }

        public bool SetName(string value) => SetField(ref _name, value);

        public bool SetNameWithExplicitName(string value, string propertyName)
            => SetField(ref _name, value, propertyName);

        public void Raise(string propertyName) => OnPropertyChanged(propertyName);

        public void RaiseWithoutExplicitName() => OnPropertyChanged();

        public void RaiseMultiple(params string[] propertyNames) => OnPropertiesChanged(propertyNames);
    }

    private sealed class OverridingObject : NotifyPropertyChangedBase
    {
        private string _value;

        public List<string> OverriddenNames { get; } = new();

        public string Value
        {
            get => _value;
            set => SetField(ref _value, value);
        }

        protected override void OnPropertyChanged(string propertyName = null)
        {
            OverriddenNames.Add(propertyName);
            base.OnPropertyChanged(propertyName);
        }
    }

    private static List<string> RecordNames(NotifyPropertyChangedBase source)
    {
        var names = new List<string>();
        source.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void SetField_WhenValueChanges_UpdatesFieldAndRaisesEventWithCallerMemberName()
    {
        var obj = new SampleObject();
        var names = new List<string>();
        var senders = new List<object>();
        obj.PropertyChanged += (sender, e) =>
        {
            senders.Add(sender);
            names.Add(e.PropertyName);
        };

        obj.Name = "changed";

        Assert.Equal("changed", obj.Name);
        Assert.Equal("Name", Assert.Single(names));
        Assert.Same(obj, Assert.Single(senders));
    }

    [Fact]
    public void SetField_WhenValueIsEqual_ReturnsFalseAndDoesNotRaise()
    {
        var obj = new SampleObject();
        int callCount = 0;
        obj.PropertyChanged += (_, _) => callCount++;

        Assert.False(obj.SetName("init"));

        Assert.Equal(0, callCount);
        Assert.Equal("init", obj.Name);
    }

    [Fact]
    public void SetField_FromCallerMethod_ReturnsTrueAndUsesCallerMethodName()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        Assert.True(obj.SetName("changed"));

        Assert.Equal("changed", obj.Name);
        Assert.Equal(new[] { nameof(SampleObject.SetName) }, names);
    }

    [Fact]
    public void SetField_WithNullAndBack_RaisesOnlyOnActualChange()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.Name = null;
        Assert.Null(obj.Name);
        obj.Name = null;

        Assert.Equal(new[] { "Name" }, names);
    }

    [Fact]
    public void SetField_WithNullableValueType_RaisesOnlyOnActualChange()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        Assert.Null(obj.NullableNumber);
        obj.NullableNumber = null;
        Assert.Empty(names);

        obj.NullableNumber = 5;
        obj.NullableNumber = 5;

        Assert.Equal(new[] { nameof(SampleObject.NullableNumber) }, names);
        Assert.Equal(5, obj.NullableNumber);
    }

    [Fact]
    public void SetField_WithExplicitPropertyName_RaisesThatName()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        Assert.True(obj.SetNameWithExplicitName("changed", "CustomName"));

        Assert.Equal(new[] { "CustomName" }, names);
    }

    [Fact]
    public void SetField_WithValueType_RaisesOnlyForNumber()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.Number = 0;
        Assert.Empty(names);

        obj.Number = 7;
        Assert.Equal(new[] { nameof(SampleObject.Number) }, names);
        Assert.Equal(7, obj.Number);
    }

    [Fact]
    public void OnPropertyChanged_WithExplicitName_RaisesEvent()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.Raise("Manual");

        Assert.Equal(new[] { "Manual" }, names);
    }

    [Fact]
    public void OnPropertyChanged_WithoutExplicitName_UsesCallerMemberName()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.RaiseWithoutExplicitName();

        Assert.Equal(new[] { nameof(SampleObject.RaiseWithoutExplicitName) }, names);
    }

    [Fact]
    public void OnPropertyChanged_WithNullName_RaisesEventWithNullName()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.Raise(null);

        Assert.Equal(new string[] { null }, names);
    }

    [Fact]
    public void OnPropertiesChanged_RaisesOneEventPerNameInOrder()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.RaiseMultiple("First", "Second", "Third");

        Assert.Equal(new[] { "First", "Second", "Third" }, names);
    }

    [Fact]
    public void OnPropertiesChanged_WithNoNames_RaisesNothing()
    {
        var obj = new SampleObject();
        var names = RecordNames(obj);

        obj.RaiseMultiple();

        Assert.Empty(names);
    }

    [Fact]
    public void OnPropertiesChanged_WithNullArray_Throws()
    {
        var obj = new SampleObject();

        Assert.ThrowsAny<Exception>(() => obj.RaiseMultiple(null));
    }

    [Fact]
    public void SetField_WithoutSubscribers_DoesNotThrow()
    {
        var obj = new SampleObject();

        Assert.True(obj.SetName("changed"));
        obj.Raise("Manual");
        obj.RaiseMultiple("A", "B");

        Assert.Equal("changed", obj.Name);
    }

    [Fact]
    public void PropertyChanged_MultipleSubscribers_AllInvokedUntilUnsubscribed()
    {
        var obj = new SampleObject();
        var first = new List<string>();
        var second = new List<string>();
        PropertyChangedEventHandler firstHandler = (_, e) => first.Add(e.PropertyName);
        PropertyChangedEventHandler secondHandler = (_, e) => second.Add(e.PropertyName);
        obj.PropertyChanged += firstHandler;
        obj.PropertyChanged += secondHandler;

        obj.Raise("A");
        obj.PropertyChanged -= firstHandler;
        obj.Raise("B");

        Assert.Equal(new[] { "A" }, first);
        Assert.Equal(new[] { "A", "B" }, second);
    }

    [Fact]
    public void PropertyChanged_SubscriberThrows_ExceptionPropagates()
    {
        var obj = new SampleObject();
        obj.PropertyChanged += (_, _) => throw new InvalidOperationException("handler failed");

        var exception = Assert.Throws<InvalidOperationException>(() => obj.Raise("A"));

        Assert.Equal("handler failed", exception.Message);
    }

    [Fact]
    public void OnPropertyChanged_IsVirtual_OverrideIsCalledBySetField()
    {
        var obj = new OverridingObject();
        var names = RecordNames(obj);

        obj.Value = "changed";

        Assert.Equal(new[] { "Value" }, obj.OverriddenNames);
        Assert.Equal(new[] { "Value" }, names);
    }
}
