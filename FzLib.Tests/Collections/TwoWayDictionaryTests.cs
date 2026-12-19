using System.Collections;
using FzLib.Collections;
using Xunit;

namespace FzLib.Tests.Collections;

public class TwoWayDictionaryTests
{
    private static void AssertMappingIsConsistent<TKey, TValue>(TwoWayDictionary<TKey, TValue> dictionary)
    {
        Assert.Equal(dictionary.ForwardDictionary.Count, dictionary.ReverseDictionary.Count);
        foreach (var pair in dictionary.ForwardDictionary)
        {
            Assert.True(dictionary.ReverseDictionary.TryGetValue(pair.Value, out var key));
            Assert.Equal(pair.Key, key);
        }
    }

    [Fact]
    public void Add_Should_UpdateBothDirections()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        Assert.Equal(2, dictionary.Count);
        Assert.Equal(1, dictionary["a"]);
        Assert.True(dictionary.TryGetKey(2, out var key));
        Assert.Equal("b", key);
        Assert.Equal(2, dictionary.ForwardDictionary["b"]);
        Assert.Equal("a", dictionary.ReverseDictionary[1]);
        Assert.True(dictionary.ContainsValue(1));
        Assert.Equal(new[] { "a", "b" }, dictionary.Keys.OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, dictionary.Values.OrderBy(x => x).ToArray());
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Add_WithDuplicateKey_Should_ThrowArgumentException_AndKeepStateUnchanged()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);

        Assert.Throws<ArgumentException>(() => dictionary.Add("a", 2));

        Assert.Single(dictionary);
        Assert.Equal(1, dictionary["a"]);
        Assert.False(dictionary.TryGetKey(2, out _));
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Add_WithDuplicateValue_Should_ThrowArgumentException_AndKeepStateUnchanged()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);

        Assert.Throws<ArgumentException>(() => dictionary.Add("b", 1));

        Assert.Single(dictionary);
        Assert.False(dictionary.ContainsKey("b"));
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Add_KeyValuePair_Should_DelegateToAdd()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add(new KeyValuePair<string, int>("a", 1));
        Assert.Equal(1, dictionary["a"]);
        Assert.Throws<ArgumentException>(() => dictionary.Add(new KeyValuePair<string, int>("a", 2)));
    }

    [Fact]
    public void Indexer_Get_WithMissingKey_Should_ThrowKeyNotFoundException()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        Assert.Throws<KeyNotFoundException>(() => { _ = dictionary["missing"]; });
    }

    [Fact]
    public void Indexer_Set_Should_AddNewPair()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary["a"] = 1;

        Assert.Equal(1, dictionary["a"]);
        Assert.True(dictionary.TryGetKey(1, out var key));
        Assert.Equal("a", key);
        Assert.True(dictionary.ContainsKey("a"));
        Assert.True(dictionary.ContainsValue(1));
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Indexer_Set_ExistingKey_Should_ReplaceValueAndReverseMapping()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary["a"] = 1;
        dictionary["b"] = 2;

        dictionary["a"] = 3;

        Assert.Equal(3, dictionary["a"]);
        Assert.False(dictionary.ContainsValue(1));
        Assert.True(dictionary.TryGetKey(3, out var key));
        Assert.Equal("a", key);
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Indexer_Set_WithComparerEqualValue_ShouldStoreNewValue()
    {
        var dictionary = new TwoWayDictionary<string, string>(
            StringComparer.OrdinalIgnoreCase,
            StringComparer.OrdinalIgnoreCase);
        dictionary.Add("a", "ABC");

        dictionary["a"] = "abc";

        Assert.Equal("abc", dictionary["a"]);
        Assert.Equal("abc", dictionary.ForwardDictionary["a"]);
        Assert.Equal("a", dictionary.ReverseDictionary["ABC"]);
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Indexer_Set_SameValue_Should_KeepMappingConsistent()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary["a"] = 1;
        dictionary["a"] = 1;

        Assert.Single(dictionary);
        Assert.Equal(1, dictionary["a"]);
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Indexer_SetExistingKeyWithConflictingValue_Should_NotBreakReverseMapping()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        try
        {
            dictionary["a"] = 2;
        }
        catch (ArgumentException)
        {
            // 按 Add 的语义抛出异常也是可接受的修复方式
        }

        AssertMappingIsConsistent(dictionary);

        // 冲突之后移除 b，不应连带破坏 a 的反向映射
        try
        {
            dictionary.Remove("b");
        }
        catch (ArgumentException)
        {
        }

        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Indexer_SetNewKeyWithExistingValue_Should_NotBreakReverseMapping()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        try
        {
            dictionary["c"] = 2;
        }
        catch (ArgumentException)
        {
        }

        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Contains_KeyValuePair_Should_CheckKeyAndValue()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);

        bool containsMatching = dictionary.Contains(new KeyValuePair<string, int>("a", 1));
        bool containsWrongValue = dictionary.Contains(new KeyValuePair<string, int>("a", 2));
        bool containsWrongKey = dictionary.Contains(new KeyValuePair<string, int>("b", 1));
        Assert.True(containsMatching);
        Assert.False(containsWrongValue);
        Assert.False(containsWrongKey);
    }

    [Fact]
    public void KeyValuePairOperations_Should_UseCustomComparers()
    {
        var dictionary = new TwoWayDictionary<string, string>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase);
        dictionary.Add("a", "ABC");

        bool contains = dictionary.Contains(new KeyValuePair<string, string>("A", "abc"));
        Assert.True(contains);
        Assert.True(dictionary.Remove(new KeyValuePair<string, string>("A", "abc")));
        Assert.Empty(dictionary);
        Assert.False(dictionary.ContainsValue("abc"));
    }

    [Fact]
    public void ContainsKey_And_ContainsValue_Should_UseComparers()
    {
        var dictionary = new TwoWayDictionary<string, string>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase);
        dictionary.Add("a", "X");

        Assert.True(dictionary.ContainsKey("A"));
        Assert.True(dictionary.ContainsValue("x"));
        Assert.False(dictionary.ContainsValue("y"));
    }

    [Fact]
    public void GetEnumerator_Should_EnumerateAllPairs()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        Assert.Equal(2, dictionary.Count());

        var nonGenericValues = new List<KeyValuePair<string, int>>();
        var nonGenericEnumerator = ((IEnumerable)dictionary).GetEnumerator();
        while (nonGenericEnumerator.MoveNext())
        {
            nonGenericValues.Add((KeyValuePair<string, int>)nonGenericEnumerator.Current);
        }
        Assert.Equal(2, nonGenericValues.Count);
        Assert.Contains(new KeyValuePair<string, int>("a", 1), nonGenericValues);
        Assert.Contains(new KeyValuePair<string, int>("b", 2), nonGenericValues);

        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Remove_ByKey_Should_RemoveBothDirections()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        Assert.True(dictionary.Remove("a"));
        Assert.False(dictionary.ContainsKey("a"));
        Assert.False(dictionary.ContainsValue(1));
        Assert.Single(dictionary);
        Assert.False(dictionary.Remove("missing"));
        AssertMappingIsConsistent(dictionary);
    }

    [Fact]
    public void Remove_KeyValuePair_Should_RequireValueMatch()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);

        Assert.False(dictionary.Remove(new KeyValuePair<string, int>("missing", 1)));
        Assert.False(dictionary.Remove(new KeyValuePair<string, int>("a", 2)));
        Assert.Single(dictionary);
        Assert.True(dictionary.Remove(new KeyValuePair<string, int>("a", 1)));
        Assert.Empty(dictionary);
        Assert.False(dictionary.ContainsValue(1));
    }

    [Fact]
    public void Clear_Should_ClearBothDirections()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        dictionary.Clear();

        Assert.Empty(dictionary);
        Assert.Empty(dictionary.Keys);
        Assert.Empty(dictionary.Values);
        Assert.Empty(dictionary.ForwardDictionary);
        Assert.Empty(dictionary.ReverseDictionary);
        Assert.False(dictionary.ContainsValue(1));
    }

    [Fact]
    public void TryGetKey_And_TryGetValue_Should_ReturnFalseWhenMissing()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        Assert.False(dictionary.TryGetKey(1, out var key));
        Assert.Null(key);
        Assert.False(dictionary.TryGetValue("a", out var value));
        Assert.Equal(0, value);
    }

    [Fact]
    public void IsReadOnly_Should_BeFalse()
    {
        Assert.False(new TwoWayDictionary<string, int>().IsReadOnly);
    }

    [Fact]
    public void Constructor_WithComparers_Should_UseThem()
    {
        var dictionary = new TwoWayDictionary<string, string>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase);
        dictionary.Add("a", "X");

        Assert.Equal("X", dictionary["A"]);
        Assert.True(dictionary.TryGetKey("x", out var key));
        Assert.Equal("a", key);
        Assert.Throws<ArgumentException>(() => dictionary.Add("A", "Y"));
        Assert.Throws<ArgumentException>(() => dictionary.Add("b", "x"));
    }

    [Fact]
    public void CopyTo_Should_CopyEntries()
    {
        var dictionary = new TwoWayDictionary<string, int>();
        dictionary.Add("a", 1);
        dictionary.Add("b", 2);

        var array = new KeyValuePair<string, int>[3];
        dictionary.CopyTo(array, 1);

        var copied = array.Skip(1).OrderBy(x => x.Key).ToArray();
        Assert.Equal(
            new[]
            {
                new KeyValuePair<string, int>("a", 1),
                new KeyValuePair<string, int>("b", 2),
            },
            copied);
    }
}
