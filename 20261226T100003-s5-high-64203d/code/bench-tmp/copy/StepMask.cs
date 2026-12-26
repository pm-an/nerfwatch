namespace SlackWater.Domain;

/// <summary>Sets of steps as bits in an array of words.</summary>
internal static class StepMask
{
    public const int WordBits = 64;

    /// <summary>The bits of one word that lie from first to last, both included.</summary>
    public static ulong Within(int word, int first, int last)
    {
        var head = word == first / WordBits ? ulong.MaxValue << first : ulong.MaxValue;
        var tail = word == last / WordBits ? ulong.MaxValue >> (WordBits - 1 - (last % WordBits)) : ulong.MaxValue;
        return head & tail;
    }

    /// <summary>Adds the steps from first to last, both included, to the set that starts at word <paramref name="offset"/>.</summary>
    public static void Add(ulong[] words, int offset, int first, int last)
    {
        var word = offset + (first / WordBits);
        var lastWord = offset + (last / WordBits);
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (word == lastWord)
        {
            words[word] |= head & tail;
            return;
        }

        words[word] |= head;
        for (word++; word < lastWord; word++)
        {
            words[word] = ulong.MaxValue;
        }

        words[lastWord] |= tail;
    }
}
