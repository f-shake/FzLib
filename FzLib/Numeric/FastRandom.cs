using System;

namespace FzLib.Numeric
{
    public class FastRandom
    {
        private const uint DefaultUInt32State = 0x9E3779B9u;
        private const ulong DefaultUInt64State = 0x9E3779B97F4A7C15ul;

        public FastRandom(uint state)
        {
            // xorshift 的全零状态是不动点，零种子必须替换为固定非零种子。
            uint nonzeroState = state == 0 ? DefaultUInt32State : state;
            CurrentUInt32State = nonzeroState;
            CurrentUInt64State = nonzeroState;
        }

        public FastRandom(ulong state)
        {
            uint lowState = (uint)(state % uint.MaxValue);
            // uint.MaxValue 的倍数取模后低 32 位为 0，会让 GetUInt32 退化为恒返回 0。
            CurrentUInt32State = lowState == 0 ? DefaultUInt32State : lowState;
            CurrentUInt64State = state == 0 ? DefaultUInt64State : state;
        }

        public FastRandom()
        {
            Random r = new Random();
            CurrentUInt32State = (uint)r.Next();
            CurrentUInt64State = (uint)r.Next();
        }

        public uint CurrentUInt32State { get; private set; }

        public ulong CurrentUInt64State { get; private set; }

        public uint GetUInt32()
        {
            /* Algorithm "xor" from p. 4 of Marsaglia, "Xorshift RNGs" */
            uint x = CurrentUInt32State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            CurrentUInt32State = x;
            return x;
        }

        public ulong GetUInt64()
        {
            ulong x = CurrentUInt64State;
            x ^= x << 13;
            x ^= x >> 7;
            x ^= x << 17;
            CurrentUInt64State = x;
            return x;
        }
    }

}
