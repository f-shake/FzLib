using FzLib.Collections;
using Xunit;

namespace FzLib.Tests.Collections;

public class CollectionExtensionTests
{
    [Fact]
    public void IsEmpty_Should_ReturnTrue_ForNull()
    {
        ICollection<int> collection = null;
        Assert.True(collection.IsEmpty());
    }

    [Fact]
    public void IsEmpty_Should_ReturnTrue_ForEmptyCollection()
    {
        Assert.True(Array.Empty<int>().IsEmpty());
    }

    [Fact]
    public void IsEmpty_Should_ReturnFalse_ForNonEmptyCollection()
    {
        Assert.False(new[] { 1 }.IsEmpty());
    }

    [Fact]
    public void RemoveAll_Should_RemoveAllMatchingItems()
    {
        ICollection<int> collection = new List<int> { 1, 2, 3, 4, 5 };
        collection.RemoveAll(x => x % 2 == 0);
        Assert.Equal(new[] { 1, 3, 5 }, collection.ToArray());
    }

    [Fact]
    public void RemoveAll_Should_RemoveDuplicatedMatchingItems()
    {
        ICollection<int> collection = new List<int> { 1, 1, 2, 3, 3 };
        collection.RemoveAll(x => x == 1 || x == 3);
        Assert.Equal(new[] { 2 }, collection.ToArray());
    }

    [Fact]
    public void RemoveAll_WithNullCollection_Should_DoNothing()
    {
        ICollection<int> collection = null;
        collection.RemoveAll(x => x > 0);
    }

    [Fact]
    public void RemoveAll_WithEmptyCollection_Should_NotInvokePredicate()
    {
        ICollection<int> collection = new List<int>();
        bool invoked = false;
        collection.RemoveAll(x => invoked = true);
        Assert.False(invoked);
    }

    [Fact]
    public void RemoveAll_WithNullPredicate_Should_ThrowForNonEmptyCollection()
    {
        ICollection<int> collection = new List<int> { 1 };
        Assert.Throws<ArgumentNullException>(() => collection.RemoveAll(null));
    }

    [Fact]
    public void RemoveAll_WhenNothingMatches_Should_KeepAllItems()
    {
        ICollection<int> collection = new List<int> { 1, 2, 3 };
        collection.RemoveAll(x => x > 10);
        Assert.Equal(new[] { 1, 2, 3 }, collection.ToArray());
    }
}
