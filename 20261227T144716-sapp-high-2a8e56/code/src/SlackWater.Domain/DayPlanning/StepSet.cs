using System.Numerics;
using System.Runtime.Intrinsics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Sets of arrival steps, one bit per step. A set is a run of words inside a larger array,
/// and a block of words is compared at once: the search does this many millions of times.
/// </summary>
internal static class StepSet
{
    public const int WordsPerBlock = 4;
    public const int WordCount = (((SearchWindow.StepCount - 1) / StepsPerBlock) + 1) * WordsPerBlock;

    private const int BitsPerWord = 64;
    private const int StepsPerBlock = WordsPerBlock * BitsPerWord;

    public static void Add(Span<ulong> set, int step) => set[step / BitsPerWord] |= 1UL << (step % BitsPerWord);

    /// <summary>Adds the steps from the first up to but not including the last.</summary>
    public static void AddRange(Span<ulong> set, int from, int to)
    {
        while (from < to)
        {
            var bit = from % BitsPerWord;
            var count = Math.Min(BitsPerWord - bit, to - from);
            set[from / BitsPerWord] |= ulong.MaxValue >> (BitsPerWord - count) << bit;
            from += count;
        }
    }

    public static bool Contains(ulong[] words, int setStart, int step) =>
        (words[setStart + (step / BitsPerWord)] & (1UL << (step % BitsPerWord))) != 0;

    /// <summary>The first word of the block that holds a step.</summary>
    public static int BlockOf(int step) => step / StepsPerBlock * WordsPerBlock;

    /// <summary>The first step in a set from the given step on, or null when there is none.</summary>
    public static int? FirstFrom(ulong[] words, int setStart, int step)
    {
        var word = step / BitsPerWord;
        var bits = words[setStart + word] & (ulong.MaxValue << (step % BitsPerWord));
        while (bits == 0 && ++word < WordCount)
        {
            bits = words[setStart + word];
        }

        return bits == 0 ? null : FirstStepOf(word, bits);
    }

    /// <summary>The first step in a block after leaving out some, or null when none remains.</summary>
    public static int? FirstInBlock(Vector256<ulong> block, int firstWord, int skips)
    {
        for (var word = 0; word < WordsPerBlock; word++)
        {
            var bits = block.GetElement(word);
            for (; bits != 0 && skips > 0; skips--)
            {
                bits &= bits - 1;
            }

            if (bits != 0)
            {
                return FirstStepOf(firstWord + word, bits);
            }
        }

        return null;
    }

    private static int FirstStepOf(int word, ulong bits) => (word * BitsPerWord) + BitOperations.TrailingZeroCount(bits);
}
