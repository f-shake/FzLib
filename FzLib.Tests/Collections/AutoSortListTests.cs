using System.Collections;
using FzLib.Collections;
using Xunit;

namespace FzLib.Tests.Collections;

public class AutoSortListTests
{
    private sealed class Item
    {
        public int Key { get; init; }
        public string Name { get; init; }
    }

    [Fact]
    public void Constructor_WithNullCompareFunc_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AutoSortList<int>(null));
        Assert.Throws<ArgumentNullException>(() => new AutoSortList<int>(null, new[] { 1, 2 }));
    }

    [Fact]
    public void Constructor_WithoutItems_Should_CreateEmptyList()
    {
        var list = new AutoSortList<int>(x => x);
        Assert.Empty(list);
        Assert.False(list.IsReadOnly);
    }

    [Fact]
    public void Constructor_WithItems_Should_SortItems()
    {
        var list = new AutoSortList<int>(x => x, new[] { 3, 1, 4, 1, 5, 9, 2 });
        Assert.Equal(new[] { 1, 1, 2, 3, 4, 5, 9 }, list.ToArray());
    }

    [Fact]
    public void Constructor_WithNullItems_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AutoSortList<int>(x => x, null));
    }

    [Fact]
    public void Constructor_WithCompareFunc_Should_SortByProjectedKey()
    {
        var list = new AutoSortList<Item>(
            x => x.Key,
            new[]
            {
                new Item { Key = 2, Name = "b" },
                new Item { Key = 1, Name = "a" },
                new Item { Key = 3, Name = "c" },
            });
        Assert.Equal(new[] { "a", "b", "c" }, list.Select(x => x.Name).ToArray());
    }

    [Fact]
    public void Add_Should_KeepSortedOrder()
    {
        var list = new AutoSortList<int>(x => x);
        foreach (var value in new[] { 5, 1, 4, 2, 3, 2 })
        {
            list.Add(value);
        }
        Assert.Equal(new[] { 1, 2, 2, 3, 4, 5 }, list.ToArray());
        Assert.Equal(6, list.Count);
    }

    [Fact]
    public void Add_ToEmptyList_Should_Work()
    {
        var list = new AutoSortList<string>(x => x);
        list.Add("b");
        list.Add("a");
        Assert.Equal(new[] { "a", "b" }, list.ToArray());
    }

    [Fact]
    public void Indexer_Get_Should_ReturnElement()
    {
        var list = new AutoSortList<int>(x => x, new[] { 10, 20 });
        Assert.Equal(10, list[0]);
        Assert.Equal(20, list[1]);
    }

    [Fact]
    public void Indexer_Get_OutOfRange_Should_ThrowArgumentOutOfRangeException()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = list[1]; });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = list[-1]; });
    }

    [Fact]
    public void Indexer_Set_Should_ThrowNotSupportedException()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1, 2 });
        Assert.Throws<NotSupportedException>(() => list[0] = 3);
    }

    [Fact]
    public void Insert_Should_ThrowNotSupportedException()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1, 2 });
        Assert.Throws<NotSupportedException>(() => list.Insert(0, 3));
    }

    [Fact]
    public void RemoveAt_Should_RemoveElementAtGivenIndex()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1, 2, 3 });
        list.RemoveAt(1);
        Assert.Equal(new[] { 1, 3 }, list.ToArray());
        Assert.Throws<ArgumentOutOfRangeException>(() => list.RemoveAt(5));
    }

    [Fact]
    public void Contains_IndexOf_Remove_Should_UseDefaultEquality()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1, 2, 2, 3 });

        bool containsTwo = list.Contains(2);
        bool containsNine = list.Contains(9);
        Assert.True(containsTwo);
        Assert.False(containsNine);
        Assert.Equal(1, list.IndexOf(2));
        Assert.Equal(-1, list.IndexOf(9));

        Assert.True(list.Remove(2));
        Assert.Equal(new[] { 1, 2, 3 }, list.ToArray());
        Assert.False(list.Remove(9));
    }

    [Fact]
    public void Clear_Should_RemoveAllElements_AndAllowAddingAgain()
    {
        var list = new AutoSortList<int>(x => x, new[] { 1, 2 });
        list.Clear();
        Assert.Empty(list);
        list.Add(5);
        list.Add(3);
        Assert.Equal(new[] { 3, 5 }, list.ToArray());
    }

    [Fact]
    public void CopyTo_Should_CopyElements()
    {
        var list = new AutoSortList<int>(x => x, new[] { 3, 1, 2 });
        var array = new int[5];
        list.CopyTo(array, 1);
        Assert.Equal(new[] { 0, 1, 2, 3, 0 }, array);
    }

    [Fact]
    public void GetEnumerator_Should_EnumerateElementsInOrder()
    {
        var list = new AutoSortList<int>(x => x, new[] { 3, 1, 2 });
        Assert.Equal(new[] { 1, 2, 3 }, list.ToArray());

        IEnumerable nonGeneric = list;
        var nonGenericValues = new List<int>();
        var nonGenericEnumerator = nonGeneric.GetEnumerator();
        while (nonGenericEnumerator.MoveNext())
        {
            nonGenericValues.Add((int)nonGenericEnumerator.Current);
        }
        Assert.Equal(new[] { 1, 2, 3 }, nonGenericValues);
    }

    [Fact]
    public void ToString_Should_JoinElementsWithComma()
    {
        var list = new AutoSortList<string>(x => x, new[] { "b", "a" });
        Assert.Equal("a, b", list.ToString());
    }

    [Fact]
    public void ToString_OnEmptyList_Should_ReturnEmptyString()
    {
        var list = new AutoSortList<int>(x => x);
        Assert.Equal(string.Empty, list.ToString());
    }
}
