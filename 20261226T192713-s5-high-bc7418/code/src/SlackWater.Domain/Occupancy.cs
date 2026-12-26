using System.Collections;
using System.Numerics;

namespace SlackWater.Domain;

/// <summary>The slots that the calls placed so far rule out.</summary>
internal sealed class Occupancy
{
    private const int BitsPerWord = 64;
    private readonly CandidateCall[] _calls;
    private readonly ConflictMap _conflicts;
    private readonly Random _random;
    private readonly BitArray _channel;
    private readonly BitArray[] _berths;

    public Occupancy(CandidateCall[] calls, int berthCount, ConflictMap conflicts, Random random)
    {
        _calls = calls;
        _conflicts = conflicts;
        _random = random;
        _channel = conflicts.CreateBits();
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => conflicts.CreateBits())];
    }

    public void Clear()
    {
        _channel.SetAll(false);
        foreach (var berth in _berths)
        {
            berth.SetAll(false);
        }
    }

    public void Add(int call, int slot, int berth)
    {
        var conflicts = _conflicts.Of(call, slot);
        _channel.Or(conflicts.Channel);
        _berths[berth].Or(conflicts.Berth);
    }

    /// <summary>The first free slot of a call, at a random one of the berths that offer it.</summary>
    public (int Slot, int Berth) Earliest(int call)
    {
        var free = _calls[call].FreeWords;
        var wordCount = _calls[call].WordCount;
        var firstWord = _conflicts.FirstWords[call];
        var channel = ConflictMap.Words(_channel);
        var (bestSlot, bestBerth, ties) = (int.MaxValue, 0, 1);
        for (var berth = 0; berth < _berths.Length; berth++)
        {
            var occupied = ConflictMap.Words(_berths[berth]);
            var slot = int.MaxValue;
            for (var word = 0; word < wordCount && slot == int.MaxValue; word++)
            {
                var open = free[(berth * wordCount) + word];
                if (open != 0)
                {
                    open &= ~(channel[firstWord + word] | occupied[firstWord + word]);
                    slot = open == 0 ? slot : (word * BitsPerWord) + BitOperations.TrailingZeroCount(open);
                }
            }

            if (slot < bestSlot)
            {
                (bestSlot, bestBerth, ties) = (slot, berth, 1);
            }
            else if (slot == bestSlot && slot != int.MaxValue && _random.Next(++ties) == 0)
            {
                bestBerth = berth;
            }
        }

        return bestSlot == int.MaxValue ? (DayPlan.LeftOut, 0) : (bestSlot, bestBerth);
    }
}
