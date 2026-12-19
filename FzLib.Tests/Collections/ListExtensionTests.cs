using FzLib.Collections;
using Xunit;

namespace FzLib.Tests.Collections;

public class ListExtensionTests
{
    [Fact]
    public void Batch_WithRemainder_Should_ReturnFullAndLastPartialBatch()
    {
        IList<int> list = new List<int> { 1, 2, 3, 4, 5 };
        var batches = list.Batch(2).ToList();
        Assert.Equal(3, batches.Count);
        Assert.Equal(new[] { 1, 2 }, batches[0]);
        Assert.Equal(new[] { 3, 4 }, batches[1]);
        Assert.Equal(new[] { 5 }, batches[2]);
    }

    [Fact]
    public void Batch_WithExactMultiple_Should_ReturnAllFullBatches()
    {
        IList<int> list = new List<int> { 1, 2, 3, 4 };
        var batches = list.Batch(2).ToList();
        Assert.Equal(2, batches.Count);
        Assert.Equal(new[] { 1, 2 }, batches[0]);
        Assert.Equal(new[] { 3, 4 }, batches[1]);
    }

    [Fact]
    public void Batch_WithEmptyList_Should_ReturnNoBatch()
    {
        IList<int> list = new List<int>();
        Assert.Empty(list.Batch(3));
    }

    [Fact]
    public void Batch_WithBatchSizeGreaterThanCount_Should_ReturnSingleBatch()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        var batches = list.Batch(10).ToList();
        Assert.Single(batches);
        Assert.Equal(new[] { 1, 2, 3 }, batches[0]);
    }

    [Fact]
    public void Batch_WithBatchSizeOne_Should_ReturnSingleItemBatches()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        var batches = list.Batch(1).ToList();
        Assert.Equal(3, batches.Count);
        Assert.All(batches, batch => Assert.Single(batch));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Batch_WithNonPositiveBatchSize_Should_ThrowArgumentOutOfRangeException(int batchSize)
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Throws<ArgumentOutOfRangeException>(() => list.Batch(batchSize).ToList());
    }

    [Fact]
    public void Batch_WithNullList_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((IList<int>)null).Batch(2).ToList());
    }

    [Fact]
    public void ContainsAll_Should_ReturnTrue_WhenAllItemsExist()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.True(list.ContainsAll(new[] { 1, 3 }));
        Assert.True(list.ContainsAll(new[] { 2 }));
        Assert.True(list.ContainsAll(Array.Empty<int>()));
    }

    [Fact]
    public void ContainsAll_Should_ReturnFalse_WhenAnyItemMissing()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.False(list.ContainsAll(new[] { 1, 4 }));
    }

    [Fact]
    public void ContainsAll_WithNullItems_Should_ReturnFalse()
    {
        IList<int> list = new List<int> { 1, 2 };
        Assert.False(list.ContainsAll(null));
    }

    [Fact]
    public void ContainsAll_WithEmptyOrNullList_Should_ReturnFalse()
    {
        Assert.False(new List<int>().ContainsAll(new[] { 1 }));
        IList<int> nullList = null;
        Assert.False(nullList.ContainsAll(new[] { 1 }));
    }

    [Fact]
    public void ContainsAny_Should_ReturnTrue_WhenAnyItemExists()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.True(list.ContainsAny(new[] { 4, 3 }));
        Assert.True(list.ContainsAny(new[] { 1 }));
    }

    [Fact]
    public void ContainsAny_Should_ReturnFalse_WhenNoItemExists()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.False(list.ContainsAny(new[] { 4, 5 }));
        Assert.False(list.ContainsAny(Array.Empty<int>()));
    }

    [Fact]
    public void ContainsAny_WithNullItems_Should_ReturnFalse()
    {
        IList<int> list = new List<int> { 1, 2 };
        Assert.False(list.ContainsAny(null));
    }

    [Fact]
    public void ContainsAny_WithEmptyOrNullList_Should_ReturnFalse()
    {
        Assert.False(new List<int>().ContainsAny(new[] { 1 }));
        IList<int> nullList = null;
        Assert.False(nullList.ContainsAny(new[] { 1 }));
    }

    [Fact]
    public void EndsWith_WithMatchingSuffix_Should_ReturnTrue()
    {
        IList<int> source = new List<int> { 1, 2, 3, 4 };
        Assert.True(source.EndsWith(new List<int> { 3, 4 }));
        Assert.True(source.EndsWith(new List<int> { 1, 2, 3, 4 }));
    }

    [Fact]
    public void EndsWith_WithNonMatchingSuffix_Should_ReturnFalse()
    {
        IList<int> source = new List<int> { 1, 2, 3 };
        Assert.False(source.EndsWith(new List<int> { 2, 3, 4 }));
        Assert.False(source.EndsWith(new List<int> { 1, 2, 4 }));
    }

    [Fact]
    public void EndsWith_WithEmptySuffix_Should_ReturnTrue()
    {
        IList<int> source = new List<int> { 1 };
        Assert.True(source.EndsWith(new List<int>()));
    }

    [Fact]
    public void EndsWith_WithSuffixLongerThanSource_Should_ReturnFalse()
    {
        IList<int> source = new List<int> { 1 };
        Assert.False(source.EndsWith(new List<int> { 1, 2 }));
    }

    [Fact]
    public void EndsWith_Should_HandleNullElements()
    {
        IList<string> source = new List<string> { "a", null };
        Assert.True(source.EndsWith(new List<string> { null }));
    }

    [Fact]
    public void EndsWith_WithNullArguments_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IList<int>)null).EndsWith(new List<int>()); });
        Assert.Throws<ArgumentNullException>(() => { _ = new List<int>().EndsWith(null); });
    }

    [Fact]
    public void FindIndex_Should_ReturnFirstMatchingIndex()
    {
        IList<int> list = new List<int> { 5, 2, 3, 2 };
        Assert.Equal(1, list.FindIndex(x => x == 2));
        Assert.Equal(-1, list.FindIndex(x => x == 9));
    }

    [Fact]
    public void FindLastIndex_Should_ReturnLastMatchingIndex()
    {
        IList<int> list = new List<int> { 5, 2, 3, 2 };
        Assert.Equal(3, list.FindLastIndex(x => x == 2));
        Assert.Equal(-1, list.FindLastIndex(x => x == 9));
    }

    [Fact]
    public void FindIndex_OnEmptyList_Should_ReturnMinusOne()
    {
        IList<int> list = new List<int>();
        Assert.Equal(-1, list.FindIndex(_ => true));
        Assert.Equal(-1, list.FindLastIndex(_ => true));
    }

    [Fact]
    public void LastIndex_Should_ReturnCountMinusOne()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Equal(2, list.LastIndex());
        Assert.Equal(-1, new List<int>().LastIndex());
    }

    [Fact]
    public void RemoveAll_Should_RemoveAllMatchingElements()
    {
        IList<int> list = new List<int> { 1, 2, 2, 3, 4 };
        list.RemoveAll(x => x % 2 == 0);
        Assert.Equal(new[] { 1, 3 }, list.ToArray());
    }

    [Fact]
    public void RemoveAll_WithNullList_Should_DoNothing()
    {
        IList<int> list = null;
        list.RemoveAll(x => true);
    }

    [Fact]
    public void RemoveAll_WithEmptyList_Should_NotInvokePredicate()
    {
        IList<int> list = new List<int>();
        bool invoked = false;
        list.RemoveAll(x => invoked = true);
        Assert.False(invoked);
    }

    [Fact]
    public void SafeGet_Should_ReturnElement_ForValidIndex()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Equal(1, list.SafeGet(0));
        Assert.Equal(3, list.SafeGet(2));
    }

    [Fact]
    public void SafeGet_Should_ReturnDefaultValue_ForInvalidIndexOrNullList()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Equal(0, list.SafeGet(-1));
        Assert.Equal(0, list.SafeGet(3));
        Assert.Equal(-1, list.SafeGet(3, -1));
        Assert.Equal(-1, list.SafeGet(-1, -1));
        IList<int> nullList = null;
        Assert.Equal(0, nullList.SafeGet(0));
        Assert.Equal(-1, nullList.SafeGet(0, -1));
    }

    [Fact]
    public void SafeGet_Should_ReturnNull_ForReferenceTypeDefault()
    {
        IList<string> list = new List<string> { "a" };
        Assert.Null(list.SafeGet(1));
    }

    [Fact]
    public void Shuffle_Should_PreserveAllElements()
    {
        IList<int> list = Enumerable.Range(0, 100).ToList();
        list.Shuffle();
        Assert.Equal(100, list.Count);
        Assert.Equal(Enumerable.Range(0, 100).ToArray(), list.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void Shuffle_WithEmptyOrSingleElementList_Should_NotThrow()
    {
        IList<int> empty = new List<int>();
        empty.Shuffle();
        Assert.Empty(empty);

        IList<int> single = new List<int> { 1 };
        single.Shuffle();
        Assert.Equal(new[] { 1 }, single.ToArray());
    }

    [Fact]
    public async Task Shuffle_ConcurrentCalls_Should_PreserveAllElements()
    {
        var tasks = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            IList<int> list = Enumerable.Range(0, 200).ToList();
            list.Shuffle();
            return list.OrderBy(x => x).ToArray();
        })).ToArray();

        var results = await Task.WhenAll(tasks);
        var expected = Enumerable.Range(0, 200).ToArray();
        foreach (var result in results)
        {
            Assert.Equal(expected, result);
        }
    }

    [Fact]
    public void Slice_Should_ReturnRequestedRange()
    {
        IList<int> list = new List<int> { 1, 2, 3, 4 };
        Assert.Equal(new[] { 2, 3 }, list.Slice(1, 2));
        Assert.Equal(new[] { 1, 2, 3, 4 }, list.Slice(0, 4));
        Assert.Equal(new[] { 4 }, list.Slice(3, 1));
    }

    [Fact]
    public void Slice_WithCountLargerThanRemaining_Should_Clamp()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Equal(new[] { 2, 3 }, list.Slice(1, 100));
        Assert.Equal(new[] { 3 }, list.Slice(2, 2));
    }

    [Fact]
    public void Slice_WithInvalidArguments_Should_ReturnEmptyList()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        Assert.Empty(list.Slice(-1, 2));
        Assert.Empty(list.Slice(0, 0));
        Assert.Empty(list.Slice(0, -1));
        Assert.Empty(list.Slice(3, 1));
        Assert.Empty(list.Slice(10, 1));
        IList<int> nullList = null;
        Assert.Empty(nullList.Slice(0, 1));
        IList<int> emptyList = new List<int>();
        Assert.Empty(emptyList.Slice(0, 1));
    }

    [Fact(Skip = "新发现兼容性问题：net10.0 的 List<T> 新增实例方法 Slice(int,int)，会遮蔽 ListExtension.Slice，使扩展方法对无效区间的容错语义在 List<T> 上失效（ListExtension.cs:140-147）")]
    public void Slice_OnListInstance_Should_UseExtensionTolerantSemantics()
    {
        var list = new List<int>();
        // 若调用扩展方法应返回空列表；当前绑定到 List<T>.Slice 会抛 ArgumentException
        Assert.Empty(list.Slice(0, 1));
    }

    [Fact]
    public void Swap_Should_ExchangeElements()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        list.Swap(0, 2);
        Assert.Equal(new[] { 3, 2, 1 }, list.ToArray());
        list.Swap(1, 1);
        Assert.Equal(new[] { 3, 2, 1 }, list.ToArray());
    }

    [Fact]
    public void Swap_WithInvalidIndexes_Should_DoNothing()
    {
        IList<int> list = new List<int> { 1, 2, 3 };
        list.Swap(-1, 0);
        list.Swap(0, -1);
        list.Swap(0, 3);
        list.Swap(3, 0);
        Assert.Equal(new[] { 1, 2, 3 }, list.ToArray());

        IList<int> nullList = null;
        nullList.Swap(0, 1);
    }
}
