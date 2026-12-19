using FzLib.Numeric;
using Xunit;

namespace FzLib.Tests.Numeric
{
    public class FastRandomTests
    {
        private static uint NextUInt32(uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        private static ulong NextUInt64(ulong state)
        {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            return state;
        }

        [Fact]
        public void Constructor_UInt32State_InitializesBothStates()
        {
            var random = new FastRandom(123456u);

            Assert.Equal(123456u, random.CurrentUInt32State);
            Assert.Equal(123456ul, random.CurrentUInt64State);
        }

        [Fact]
        public void Constructor_UInt64State_InitializesStates()
        {
            const ulong state = 0x1_2345_6789UL;

            var random = new FastRandom(state);

            Assert.Equal((uint)(state % uint.MaxValue), random.CurrentUInt32State);
            Assert.Equal(state, random.CurrentUInt64State);
        }

        [Fact]
        public void Constructor_Default_ProducesUsableStates()
        {
            var random = new FastRandom();

            uint value32 = random.GetUInt32();
            Assert.Equal(value32, random.CurrentUInt32State);
            ulong value64 = random.GetUInt64();
            Assert.Equal(value64, random.CurrentUInt64State);
        }

        [Fact]
        public void GetUInt32_SeedOne_MatchesKnownXorShiftValue()
        {
            var random = new FastRandom(1u);

            Assert.Equal(270369u, random.GetUInt32());
            Assert.Equal(270369u, random.CurrentUInt32State);
        }

        [Theory]
        [InlineData(1u)]
        [InlineData(123456u)]
        [InlineData(uint.MaxValue)]
        public void GetUInt32_UpdatesState_MatchesXorShift(uint seed)
        {
            var random = new FastRandom(seed);
            uint expected = seed;

            for (int i = 0; i < 100; i++)
            {
                expected = NextUInt32(expected);
                Assert.Equal(expected, random.GetUInt32());
                Assert.Equal(expected, random.CurrentUInt32State);
            }
        }

        [Theory]
        [InlineData(1ul)]
        [InlineData(0x123456789ABCDEFul)]
        [InlineData(ulong.MaxValue)]
        public void GetUInt64_UpdatesState_MatchesXorShift(ulong seed)
        {
            var random = new FastRandom(seed);
            ulong expected = seed;

            for (int i = 0; i < 100; i++)
            {
                expected = NextUInt64(expected);
                Assert.Equal(expected, random.GetUInt64());
                Assert.Equal(expected, random.CurrentUInt64State);
            }
        }

        [Fact]
        public void GetUInt32_DoesNotChangeUInt64State()
        {
            var random = new FastRandom(42u);

            for (int i = 0; i < 10; i++)
            {
                random.GetUInt32();
                Assert.Equal(42ul, random.CurrentUInt64State);
            }
        }

        [Fact]
        public void GetUInt64_DoesNotChangeUInt32State()
        {
            var random = new FastRandom(42u);

            for (int i = 0; i < 10; i++)
            {
                random.GetUInt64();
                Assert.Equal(42u, random.CurrentUInt32State);
            }
        }

        [Fact]
        public void ZeroSeed_ShouldNotProduceAlwaysZero()
        {
            var random = new FastRandom(0u);

            Assert.NotEqual(0u, random.GetUInt32());
            Assert.NotEqual(0ul, random.GetUInt64());
        }

        [Theory]
        [InlineData(4294967295UL)]
        [InlineData(8589934590UL)]
        [InlineData(12884901885UL)]
        public void Constructor_UInt64MultipleOfUIntMaxValue_ShouldNotDegenerateUInt32(ulong seed)
        {
            var random = new FastRandom(seed);

            Assert.NotEqual(0u, random.GetUInt32());
        }
    }
}
