using System.Numerics;

namespace SlackWater.Domain;

/// <summary>One bit per minute in which an added transit holds the channel.</summary>
internal sealed class ChannelBook(int minutes)
{
    private readonly ulong[] _words = new ulong[(minutes >> 6) + 1];

    public void Book(int from, int to, bool taken)
    {
        for (var index = from >> 6; index <= (to - 1) >> 6; index++)
        {
            var mask = Mask(index, from, to);
            _words[index] = taken ? _words[index] | mask : _words[index] & ~mask;
        }
    }

    /// <summary>The last taken minute in [from, to), or -1 when the channel is free then.</summary>
    public int LastTaken(int from, int to)
    {
        // Nothing is ever booked past the end, and a bumped arrival may look there.
        to = Math.Min(to, _words.Length << 6);
        if (from >= to)
        {
            return -1;
        }

        // The masks are written out: this is the hottest loop of a search that must be quick in a Debug build.
        var first = from >> 6;
        var index = (to - 1) >> 6;
        var word = _words[index] & (~0UL >> (63 - ((to - 1) & 63)));
        while (true)
        {
            if (index == first)
            {
                word &= ~0UL << from;
            }

            if (word != 0)
            {
                return (index << 6) + 63 - BitOperations.LeadingZeroCount(word);
            }

            if (index == first)
            {
                return -1;
            }

            word = _words[--index];
        }
    }

    private static ulong Mask(int index, int from, int to)
    {
        var mask = ~0UL;
        if (index == from >> 6)
        {
            mask &= ~0UL << from;
        }

        if (index == (to - 1) >> 6)
        {
            mask &= ~0UL >> (63 - ((to - 1) & 63));
        }

        return mask;
    }
}
