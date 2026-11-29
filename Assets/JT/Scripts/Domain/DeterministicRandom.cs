namespace JT.Domain
{
    internal struct DeterministicRandom
    {
        private uint _state;

        public DeterministicRandom(int seed)
        {
            _state = unchecked((uint)seed);
            if (_state == 0) _state = 0x6D2B79F5u;
        }

        public uint NextUInt()
        {
            uint value = _state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _state = value;
            return value;
        }

        public int NextInt(int exclusiveMaximum)
        {
            if (exclusiveMaximum <= 0) return 0;
            return (int)(NextUInt() % (uint)exclusiveMaximum);
        }
    }
}
