namespace SanBuQi.Core
{
    // PCG XSH-RR 64/32. All overflow is part of the specified algorithm.
    public struct Pcg32
    {
        public ulong State;
        public ulong Stream;
        public Pcg32(ulong seed, ulong stream)
        {
            State = 0;
            Stream = unchecked((stream << 1) | 1UL);
            Next();
            State = unchecked(State + seed);
            Next();
        }
        public uint Next()
        {
            ulong old = State;
            State = unchecked(old * 6364136223846793005UL + Stream);
            uint value = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (value >> rotation) | (value << ((-rotation) & 31));
        }
        public int NextInt(int bound)
        {
            if (bound <= 0) throw new System.ArgumentOutOfRangeException(nameof(bound));
            uint unsigned = (uint)bound;
            uint threshold = unchecked(0u - unsigned) % unsigned;
            uint value;
            do { value = Next(); } while (value < threshold);
            return (int)(value % unsigned);
        }
    }
}
