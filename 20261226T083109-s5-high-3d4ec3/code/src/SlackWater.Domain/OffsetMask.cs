using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A set of arrival offsets, counted in search steps from the requested arrival.</summary>
internal sealed class OffsetMask
{
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    public static readonly int Count = (int)(TimeSpan.FromHours(48) / Step) + 1;

    private const int WordBits = 64;
    private readonly ulong[] words = new ulong[(Count + WordBits - 1) / WordBits];

    public bool IsEmpty => !words.AsSpan().ContainsAnyExcept(0UL);

    public void Clear() => Array.Clear(words);

    public void Add(int offset) => words[offset / WordBits] |= 1UL << offset;

    public void AddRange(int first, int last)
    {
        var firstWord = first / WordBits;
        var lastWord = last / WordBits;
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (firstWord == lastWord)
        {
            words[firstWord] |= head & tail;
            return;
        }

        words[firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            words[word] = ulong.MaxValue;
        }

        words[lastWord] |= tail;
    }

    /// <summary>The lowest offset in this set and in neither other set, or <see cref="Count"/> when there is none.</summary>
    public int FirstOutside(OffsetMask one, OffsetMask two)
    {
        var mine = words;
        var first = one.words;
        var second = two.words;
        for (var word = 0; word < mine.Length; word++)
        {
            var left = mine[word] & ~(first[word] | second[word]);
            if (left != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(left);
            }
        }

        return Count;
    }
}
