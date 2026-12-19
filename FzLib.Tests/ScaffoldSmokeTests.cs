using FzLib.Numeric;
using Xunit;

namespace FzLib.Tests;

public class ScaffoldSmokeTests
{
    [Fact]
    public void GetGreatestCommonDivisor_Should_Return_Expected_Value()
    {
        Assert.Equal(6, NumberTheory.GetGreatestCommonDivisor(12, 18));
    }
}
