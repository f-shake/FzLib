using System;
using System.IO;
using System.Linq;
using System.Threading;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileMatchHelperTests
{
    private static byte[] Bytes(int count)
    {
        return Enumerable.Range(0, count).Select(i => (byte)i).ToArray();
    }

    [Fact]
    public void Constructor_RequiresAtLeastTwoMatchModes()
    {
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(false, false, false));
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(true, false, false));
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(false, true, false));
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(false, false, true));
    }

    [Fact]
    public void Constructor_RejectsOutOfRangeTimeTolerance()
    {
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(true, true, false, -1));
        Assert.Throws<ArgumentException>(() => new FileMatchHelper(true, true, false, 61));
    }

    [Fact]
    public void Constructor_StoresProperties()
    {
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false, timeToleranceSecond: 60);

        Assert.True(helper.ByName);
        Assert.True(helper.ByLength);
        Assert.False(helper.ByTime);
        Assert.Equal(60, helper.TimeToleranceSecond);

        var second = new FileMatchHelper(byName: false, byLength: true, byTime: true, timeToleranceSecond: 0);
        Assert.False(second.ByName);
        Assert.True(second.ByLength);
        Assert.True(second.ByTime);
        Assert.Equal(0, second.TimeToleranceSecond);
    }

    [Fact]
    public void GetMatchedFiles_ByNameAndLength_IntersectsCandidates()
    {
        using var temp = new TempDirectory();
        string a = temp.WriteFile(Path.Combine("reference", "a.txt"), Bytes(10));
        string b = temp.WriteFile(Path.Combine("reference", "b.txt"), Bytes(10));
        string c = temp.WriteFile(Path.Combine("reference", "c.txt"), Bytes(20));
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));

        string queryA = temp.WriteFile(Path.Combine("query1", "a.txt"), Bytes(10));
        var matched = helper.GetMatchedFiles(new FileInfo(queryA));
        Assert.Single(matched);
        Assert.Contains(a, matched);

        string queryB = temp.WriteFile(Path.Combine("query2", "b.txt"), Bytes(20));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(queryB)));

        string queryD = temp.WriteFile(Path.Combine("query3", "d.txt"), Bytes(10));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(queryD)));

        string queryAOtherLength = temp.WriteFile(Path.Combine("query4", "a.txt"), Bytes(20));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(queryAOtherLength)));
        Assert.NotEqual(b, a);
        Assert.NotEqual(c, a);
    }

    [Fact]
    public void GetMatchedFiles_ByNameAndTime_RespectsTolerance()
    {
        using var temp = new TempDirectory();
        DateTime time = new(2024, 3, 4, 5, 6, 7, DateTimeKind.Local);
        string reference = temp.WriteFile(Path.Combine("reference", "a.txt"), Bytes(5));
        File.SetLastWriteTime(reference, time);
        string sameTime = temp.WriteFile(Path.Combine("query1", "a.txt"), Bytes(5));
        File.SetLastWriteTime(sameTime, time);
        string withinTolerance = temp.WriteFile(Path.Combine("query2", "a.txt"), Bytes(5));
        File.SetLastWriteTime(withinTolerance, time.AddSeconds(2));
        string outsideTolerance = temp.WriteFile(Path.Combine("query3", "a.txt"), Bytes(5));
        File.SetLastWriteTime(outsideTolerance, time.AddSeconds(3));

        var helper = new FileMatchHelper(byName: true, byLength: false, byTime: true, timeToleranceSecond: 2);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));

        Assert.Contains(reference, helper.GetMatchedFiles(new FileInfo(sameTime)));
        Assert.Contains(reference, helper.GetMatchedFiles(new FileInfo(withinTolerance)));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(outsideTolerance)));
    }

    [Fact]
    public void GetMatchedFiles_ByNameAndTime_DisjointCandidates_ReturnsEmpty()
    {
        using var temp = new TempDirectory();
        DateTime time = new(2024, 3, 4, 5, 6, 7, DateTimeKind.Local);
        temp.WriteFile(Path.Combine("reference", "a.txt"), Bytes(5));
        string b = temp.WriteFile(Path.Combine("reference", "b.txt"), Bytes(5));
        File.SetLastWriteTime(b, time);
        var helper = new FileMatchHelper(byName: true, byLength: false, byTime: true, timeToleranceSecond: 0);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));
        string query = temp.WriteFile(Path.Combine("query", "a.txt"), Bytes(5));
        File.SetLastWriteTime(query, time);

        // 名称候选只有 a.txt；指定时间点只有 b.txt，二者交集为空。
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(query)));
    }

    [Fact]
    public void GetMatchedFiles_ByLengthAndTime_Intersects()
    {
        using var temp = new TempDirectory();
        DateTime time = new(2024, 3, 4, 5, 6, 7, DateTimeKind.Local);
        string x = temp.WriteFile(Path.Combine("reference", "x.bin"), Bytes(10));
        File.SetLastWriteTime(x, time);
        string y = temp.WriteFile(Path.Combine("reference", "y.bin"), Bytes(20));
        File.SetLastWriteTime(y, time);
        string z = temp.WriteFile(Path.Combine("reference", "z.bin"), Bytes(10));
        File.SetLastWriteTime(z, time.AddSeconds(10));

        var helper = new FileMatchHelper(byName: false, byLength: true, byTime: true, timeToleranceSecond: 1);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));

        string query1 = temp.WriteFile(Path.Combine("query1", "q.bin"), Bytes(10));
        File.SetLastWriteTime(query1, time.AddSeconds(1));
        var matched1 = helper.GetMatchedFiles(new FileInfo(query1));
        Assert.Single(matched1);
        Assert.Contains(x, matched1);

        string query2 = temp.WriteFile(Path.Combine("query2", "q.bin"), Bytes(20));
        File.SetLastWriteTime(query2, time.AddSeconds(1));
        var matched2 = helper.GetMatchedFiles(new FileInfo(query2));
        Assert.Single(matched2);
        Assert.Contains(y, matched2);

        string query3 = temp.WriteFile(Path.Combine("query3", "q.bin"), Bytes(10));
        File.SetLastWriteTime(query3, time.AddSeconds(5));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(query3)));
    }

    [Fact]
    public void GetMatchedFiles_AllThreeModes_Intersects()
    {
        using var temp = new TempDirectory();
        DateTime time = new(2024, 3, 4, 5, 6, 7, DateTimeKind.Local);
        string reference = temp.WriteFile(Path.Combine("reference", "a.txt"), Bytes(10));
        File.SetLastWriteTime(reference, time);
        string other = temp.WriteFile(Path.Combine("reference", "other.txt"), Bytes(10));
        File.SetLastWriteTime(other, time);

        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: true, timeToleranceSecond: 0);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));

        string same = temp.WriteFile(Path.Combine("query1", "a.txt"), Bytes(10));
        File.SetLastWriteTime(same, time);
        var matched = helper.GetMatchedFiles(new FileInfo(same));
        Assert.Single(matched);
        Assert.Contains(reference, matched);

        string differentLength = temp.WriteFile(Path.Combine("query2", "a.txt"), Bytes(20));
        File.SetLastWriteTime(differentLength, time);
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(differentLength)));

        string differentTime = temp.WriteFile(Path.Combine("query3", "a.txt"), Bytes(10));
        File.SetLastWriteTime(differentTime, time.AddSeconds(1));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(differentTime)));
    }

    [Fact]
    public void AddReferenceDir_EmptyDirectory_YieldsNoMatches()
    {
        using var temp = new TempDirectory();
        temp.CreateDir("reference");
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));

        string query = temp.WriteFile(Path.Combine("query", "a.txt"), Bytes(5));
        Assert.Empty(helper.GetMatchedFiles(new FileInfo(query)));
    }

    [Fact]
    public void Clear_RemovesAllReferences()
    {
        using var temp = new TempDirectory();
        temp.WriteFile(Path.Combine("reference", "a.txt"), Bytes(5));
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false);
        helper.AddReferenceDir(Path.Combine(temp.Root, "reference"));
        string query = temp.WriteFile(Path.Combine("query", "a.txt"), Bytes(5));
        Assert.NotEmpty(helper.GetMatchedFiles(new FileInfo(query)));

        helper.Clear();

        Assert.Empty(helper.GetMatchedFiles(new FileInfo(query)));
    }

    [Fact]
    public void AddReferenceDir_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        using var temp = new TempDirectory();
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false);
        string missing = Path.Combine(temp.Root, "missing");

        Assert.Throws<DirectoryNotFoundException>(() => helper.AddReferenceDir(missing));
    }

    [Fact]
    public void AddReferenceDir_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("reference", "a.txt"), "a");
        var helper = new FileMatchHelper(byName: true, byLength: true, byTime: false);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            helper.AddReferenceDir(Path.Combine(temp.Root, "reference"), cts.Token));
    }
}
