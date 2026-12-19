using System.Collections.Specialized;
using System.ComponentModel;
using FzLib.Text;
using Xunit;

namespace FzLib.Tests.Text;

public class ObservableStringListTests
{
    [Fact]
    public void DefaultConstructor_Should_CreateEmptyList()
    {
        var list = new ObservableStringList();
        Assert.Empty(list);
        Assert.Empty(list.Trimmed);
    }

    [Fact]
    public void Constructor_WithEditableStrings_Should_CopyInOrder()
    {
        var source = new List<EditableString> { new("b"), new("a"), new("c") };
        var list = new ObservableStringList((IEnumerable<EditableString>)source);

        Assert.Equal(new[] { "b", "a", "c" }, list.Select(x => x.Value).ToArray());
        Assert.Equal(3, list.Count);

        source.Clear();
        Assert.Equal(3, list.Count);
    }

    [Fact]
    public void ListConstructor_WithEditableStrings_Should_CopyInOrder()
    {
        var source = new List<EditableString> { new("x"), new("y") };
        var list = new ObservableStringList(source);
        Assert.Equal(new[] { "x", "y" }, list.Select(x => x.Value).ToArray());
    }

    [Fact]
    public void Constructor_WithStrings_Should_ConvertToEditableStrings()
    {
        var list = new ObservableStringList(new[] { "a", "b", null, "" });

        Assert.Equal(4, list.Count);
        Assert.All(list, item => Assert.NotNull(item));
        Assert.Equal(new[] { "a", "b", null, "" }, list.Select(x => x.Value).ToArray());
    }

    [Fact]
    public void ListConstructor_WithStrings_Should_ConvertToEditableStrings()
    {
        var source = new List<string> { "c", "d" };
        var list = new ObservableStringList(source);
        Assert.Equal(new[] { "c", "d" }, list.Select(x => x.Value).ToArray());
    }

    [Fact]
    public void Constructor_WithNullEnumerable_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ObservableStringList((IEnumerable<string>)null));
        Assert.Throws<ArgumentNullException>(() => new ObservableStringList((List<string>)null));
        Assert.Throws<ArgumentNullException>(() => new ObservableStringList((IEnumerable<EditableString>)null));
        Assert.Throws<ArgumentNullException>(() => new ObservableStringList((List<EditableString>)null));
    }

    [Fact]
    public void AddString_Should_ConvertAndRaiseCollectionChanged()
    {
        var list = new ObservableStringList();
        var actions = new List<NotifyCollectionChangedAction>();
        list.CollectionChanged += (s, e) => actions.Add(e.Action);

        list.Add("a");

        Assert.Equal(new[] { NotifyCollectionChangedAction.Add }, actions);
        Assert.Equal("a", list[0].Value);
    }

    [Fact]
    public void RemoveAndReplace_Should_RaisePropertyChanged()
    {
        var list = new ObservableStringList(new[] { "a", "b" });
        var propertyNames = new List<string>();
        ((INotifyPropertyChanged)list).PropertyChanged += (s, e) => propertyNames.Add(e.PropertyName);

        list.RemoveAt(0);
        list[0] = new EditableString("c");

        Assert.Contains(nameof(ObservableStringList.Count), propertyNames);
        Assert.Contains("Item[]", propertyNames);
        Assert.Equal(new[] { "c" }, list.Select(x => x.Value).ToArray());
    }

    [Fact]
    public void Trimmed_Should_FilterOutNullAndWhitespaceValues()
    {
        var list = new ObservableStringList(new[] { "a", "", "   ", null, "b", "c" });
        Assert.Equal(new[] { "a", "b", "c" }, list.Trimmed.ToArray());
    }

    [Fact]
    public void Trimmed_Should_ReflectSubsequentChanges()
    {
        var list = new ObservableStringList();
        var trimmed = list.Trimmed;
        Assert.Empty(trimmed);

        list.Add("x");
        list.Add(" ");

        Assert.Equal(new[] { "x" }, trimmed.ToArray());
    }

    [Fact]
    public void Trimmed_WithNullItem_Should_IgnoreNull()
    {
        var list = new ObservableStringList((IEnumerable<EditableString>)new EditableString[] { new("a"), null });
        Assert.Equal(new[] { "a" }, list.Trimmed.ToArray());
    }
}
