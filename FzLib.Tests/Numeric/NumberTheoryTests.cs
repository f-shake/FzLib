using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using FzLib.Numeric;
using Xunit;

namespace FzLib.Tests.Numeric
{
    public class NumberTheoryTests
    {
        private static void AssertFactors(IReadOnlyDictionary<long, int> factors,
            params (long Factor, int Count)[] expected)
        {
            Assert.Equal(expected.Length, factors.Count);
            foreach ((long factor, int count) in expected)
            {
                Assert.True(factors.ContainsKey(factor), $"分解结果缺少因子 {factor}");
                Assert.Equal(count, factors[factor]);
            }
        }

        [Theory]
        [InlineData(12L, 18L, 6L)]
        [InlineData(18L, 12L, 6L)]
        [InlineData(100L, 35L, 5L)]
        [InlineData(35L, 100L, 5L)]
        [InlineData(7L, 5L, 1L)]
        [InlineData(17L, 13L, 1L)]
        [InlineData(9L, 6L, 3L)]
        [InlineData(10L, 6L, 2L)]
        [InlineData(-12L, 18L, 6L)]
        [InlineData(12L, -18L, 6L)]
        [InlineData(-12L, -18L, 6L)]
        [InlineData(5L, 0L, 5L)]
        public void GetGreatestCommonDivisor_WhenRemainderLoopRuns_ReturnsExpected(long num1, long num2, long expected)
        {
            Assert.Equal(expected, NumberTheory.GetGreatestCommonDivisor(num1, num2));
        }

        [Fact]
        public void GetGreatestCommonDivisor_BothZero_ThrowsArgumentException()
        {
            var ex = Assert.Throws<ArgumentException>(() => NumberTheory.GetGreatestCommonDivisor(0, 0));

            Assert.Contains("两个数不能同时为零", ex.Message);
        }

        [Theory]
        [InlineData(6L, 3L, 3L)]
        [InlineData(2L, 2L, 2L)]
        [InlineData(2L, 1L, 1L)]
        [InlineData(10L, 5L, 5L)]
        [InlineData(1L, 1L, 1L)]
        [InlineData(0L, 5L, 5L)]
        [InlineData(-5L, 0L, 5L)]
        public void GetGreatestCommonDivisor_DivisibleOrZeroInputs_ShouldReturnAbsoluteGcd(long num1, long num2, long expected)
        {
            Assert.Equal(expected, NumberTheory.GetGreatestCommonDivisor(num1, num2));
        }

        [Theory]
        [InlineData(12L, 18L, false)]
        [InlineData(100L, 35L, false)]
        [InlineData(7L, 5L, true)]
        [InlineData(12L, 25L, true)]
        [InlineData(17L, 13L, true)]
        [InlineData(35L, 64L, true)]
        [InlineData(-7L, 5L, true)]
        public void AreMutualPrime_ReturnsWhetherGcdIsOne(long num1, long num2, bool expected)
        {
            Assert.Equal(expected, NumberTheory.AreMutualPrime(num1, num2));
        }

        [Fact]
        public void AreMutualPrime_BothZero_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => NumberTheory.AreMutualPrime(0, 0));
        }

        [Theory]
        [InlineData(2L, 1L)]
        [InlineData(9L, 1L)]
        [InlineData(13L, 1L)]
        [InlineData(1L, 1L)]
        public void AreMutualPrime_NumberOne_ShouldBeTrue(long num1, long num2)
        {
            Assert.True(NumberTheory.AreMutualPrime(num1, num2));
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(1L)]
        [InlineData(-1L)]
        [InlineData(-1024L)]
        public void DecomposeFactor_NonPositive_ReturnsEmptyReadOnlyDictionary(long num)
        {
            IReadOnlyDictionary<long, int> factors = NumberTheory.DecomposeFactor(num);

            Assert.Empty(factors);
            Assert.IsType<ReadOnlyDictionary<long, int>>(factors);
        }

        [Fact]
        public void DecomposeFactor_Values_ReturnsPrimeFactorsAndMultiplicities()
        {
            AssertFactors(NumberTheory.DecomposeFactor(2), (2, 1));
            AssertFactors(NumberTheory.DecomposeFactor(4), (2, 2));
            AssertFactors(NumberTheory.DecomposeFactor(12), (2, 2), (3, 1));
            AssertFactors(NumberTheory.DecomposeFactor(360), (2, 3), (3, 2), (5, 1));
            AssertFactors(NumberTheory.DecomposeFactor(60060),
                (2, 2), (3, 1), (5, 1), (7, 1), (11, 1), (13, 1));
            AssertFactors(NumberTheory.DecomposeFactor(7919), (7919, 1));
            AssertFactors(NumberTheory.DecomposeFactor(1000000007L), (1000000007L, 1));
            AssertFactors(NumberTheory.DecomposeFactor(1L << 62), (2, 62));
        }

        [Fact]
        public void DecomposeFactor_Result_CannotBeModified()
        {
            IReadOnlyDictionary<long, int> factors = NumberTheory.DecomposeFactor(12);
            var dictionary = Assert.IsAssignableFrom<IDictionary<long, int>>(factors);

            Assert.True(dictionary.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => dictionary.Add(5, 1));
        }

        [Theory]
        [InlineData(5L, 2L, 3L)]
        [InlineData(5L, 3L, 2L)]
        [InlineData(5L, -2L, 2L)]
        [InlineData(7L, 3L, 5L)]
        [InlineData(7L, 2L, 4L)]
        [InlineData(7L, 6L, 6L)]
        [InlineData(7L, -6L, 1L)]
        [InlineData(10L, 3L, 7L)]
        [InlineData(10L, 7L, 3L)]
        [InlineData(10L, 9L, 9L)]
        [InlineData(11L, 7L, 8L)]
        [InlineData(97L, 5L, 39L)]
        [InlineData(100L, 3L, 67L)]
        [InlineData(100L, 11L, 91L)]
        [InlineData(5L, 1L, 1L)]
        [InlineData(100L, 1L, 1L)]
        public void GetModularInverse_CoprimeInputs_ReturnsInverse(long modulus, long number, long expected)
        {
            Assert.Equal(expected, NumberTheory.GetModularInverse(modulus, number));
        }

        [Fact]
        public void GetModularInverse_EnsurePositiveFalse_AllowsNegativeRepresentative()
        {
            Assert.Equal(-2, NumberTheory.GetModularInverse(5, 2, false));
            Assert.Equal(-33, NumberTheory.GetModularInverse(100, 3, false));
            Assert.Equal(2, NumberTheory.GetModularInverse(5, 3, false));
            Assert.Equal(3, NumberTheory.GetModularInverse(5, 2, true));
        }

        [Theory]
        [InlineData(5L, 5L)]
        [InlineData(5L, 6L)]
        [InlineData(10L, 100L)]
        [InlineData(0L, 0L)]
        [InlineData(-5L, 3L)]
        public void GetModularInverse_ModulusNotGreaterThanNumber_ThrowsArgumentException(long modulus, long number)
        {
            var ex = Assert.Throws<ArgumentException>(() => NumberTheory.GetModularInverse(modulus, number));

            Assert.Equal("modulus", ex.ParamName);
            Assert.Contains("模数必须大于被除数", ex.Message);
        }

        [Theory]
        [InlineData(6L, 4L)]
        [InlineData(12L, 8L)]
        [InlineData(10L, 5L)]
        [InlineData(5L, 0L)]
        public void GetModularInverse_NotCoprime_ThrowsException(long modulus, long number)
        {
            var ex = Assert.Throws<Exception>(() => NumberTheory.GetModularInverse(modulus, number));

            Assert.Equal("两个数不是互素的", ex.Message);
        }

        [Theory]
        [InlineData(-7L, false)]
        [InlineData(0L, false)]
        [InlineData(1L, false)]
        [InlineData(2L, true)]
        [InlineData(3L, true)]
        [InlineData(4L, false)]
        [InlineData(5L, true)]
        [InlineData(6L, false)]
        [InlineData(9L, false)]
        [InlineData(15L, false)]
        [InlineData(49L, false)]
        [InlineData(97L, true)]
        [InlineData(100L, false)]
        [InlineData(561L, false)]
        [InlineData(7917L, false)]
        [InlineData(7919L, true)]
        [InlineData(1000003L, true)]
        [InlineData(1000000007L, true)]
        [InlineData(2147483647L, true)]
        public void IsPrime_ReturnsExpected(long num, bool expected)
        {
            Assert.Equal(expected, NumberTheory.IsPrime(num));
        }

        [Theory]
        [InlineData(-5L, false)]
        [InlineData(0L, false)]
        [InlineData(1L, false)]
        [InlineData(2L, true)]
        [InlineData(3L, true)]
        [InlineData(4L, false)]
        [InlineData(6L, false)]
        [InlineData(9L, false)]
        [InlineData(11L, true)]
        [InlineData(15L, false)]
        [InlineData(97L, true)]
        [InlineData(7919L, true)]
        [InlineData(1000003L, true)]
        [InlineData(2147483647L, true)]
        public void IsProbablePrime_ReturnsExpected(long num, bool expected)
        {
            Assert.Equal(expected, NumberTheory.IsProbablePrime(new BigInteger(num)));
        }

        [Fact]
        public void IsProbablePrime_LargeMersennePrime_ReturnsTrue()
        {
            BigInteger prime = (BigInteger.One << 127) - 1;

            Assert.True(NumberTheory.IsProbablePrime(prime));
        }

        [Fact]
        public void GetProbablePrimes_ZeroToThirty_ReturnsPrimes()
        {
            BigInteger[] expected = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29 };

            Assert.Equal(expected, NumberTheory.GetProbablePrimes(0, 30).ToArray());
        }

        [Fact]
        public void GetProbablePrimes_NegativeToFive_ReturnsPrimes()
        {
            BigInteger[] expected = { 2, 3, 5 };

            Assert.Equal(expected, NumberTheory.GetProbablePrimes(-5, 5).ToArray());
        }

        [Fact]
        public void GetProbablePrimes_EmptyRanges_ReturnEmpty()
        {
            Assert.Empty(NumberTheory.GetProbablePrimes(10, 0));
            Assert.Empty(NumberTheory.GetProbablePrimes(30, 30));
            Assert.Empty(NumberTheory.GetProbablePrimes(-100, -2));
            Assert.Empty(NumberTheory.GetProbablePrimes(new BigInteger(10), new BigInteger(10)));
        }
    }
}
