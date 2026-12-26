namespace SlackWater.Domain;

/// <summary>
/// Numbers the options of all calls and answers which of them exclude each other. An option's number is its bit
/// position in a row; every call starts at a new word, so the free options of a call follow from a few word operations.
/// </summary>
internal sealed class ConflictTable
{
    public const int NoOption = -1;
    public const int WordBits = 64;

    private readonly SlotOption?[] options;
    private readonly int[] firstWords;
    private readonly int[] endOptions;
    private readonly double[] costs;
    private readonly long[] arrivals;
    private readonly ulong[]?[] rows;
    private readonly TimeSpan reach;

    /// <param name="optionsByCall">For every call its options in order of arrival, at least one.</param>
    public ConflictTable(IReadOnlyList<IReadOnlyList<SlotOption>> optionsByCall)
    {
        CallCount = optionsByCall.Count;
        firstWords = new int[CallCount + 1];
        endOptions = new int[CallCount];
        for (var call = 0; call < CallCount; call++)
        {
            endOptions[call] = (firstWords[call] * WordBits) + optionsByCall[call].Count;
            firstWords[call + 1] = (endOptions[call] + WordBits - 1) / WordBits;
        }

        options = new SlotOption?[WordCount * WordBits];
        for (var call = 0; call < CallCount; call++)
        {
            optionsByCall[call].ToArray().CopyTo(options, FirstOption(call));
        }

        costs = [.. options.Select(option => option?.Cost ?? 0)];
        arrivals = [.. options.Select(option => option?.Slot.Arrival.UtcTicks ?? 0)];
        rows = new ulong[]?[options.Length];
        reach = options.Max(option => option?.Reach) ?? TimeSpan.Zero;
        Unused = [.. options.Chunk(WordBits).Select(word => BitsWhere(word, option => option is null))];
        OptionCount = optionsByCall.Sum(list => list.Count);
    }

    public int CallCount { get; }

    public int WordCount => firstWords[CallCount];

    public int OptionCount { get; }

    /// <summary>The bits that stand for no option.</summary>
    public ulong[] Unused { get; }

    public static bool Contains(ulong[] row, int option) => ((row[option / WordBits] >> (option % WordBits)) & 1) != 0;

    public int FirstWord(int call) => firstWords[call];

    public int EndWord(int call) => firstWords[call + 1];

    public int FirstOption(int call) => firstWords[call] * WordBits;

    public int EndOption(int call) => endOptions[call];

    public double CostOf(int option) => costs[option];

    public long ArrivalOf(int option) => arrivals[option];

    public Slot SlotOf(int option) => OptionAt(option).Slot;

    public bool HasRow(int option) => rows[option] is not null;

    /// <summary>The options that cannot be combined with this one, computed on first use.</summary>
    public ulong[] Row(int option) => rows[option] ??= BuildRow(OptionAt(option));

    private SlotOption OptionAt(int option) =>
        options[option] ?? throw new ArgumentOutOfRangeException(nameof(option), option, "No option has this number.");

    private ulong[] BuildRow(SlotOption option)
    {
        var row = new ulong[WordCount];
        for (var call = 0; call < CallCount; call++)
        {
            for (var word = firstWords[call]; word < firstWords[call + 1]; word++)
            {
                var first = word * WordBits;
                var last = Math.Min(first + WordBits, endOptions[call]) - 1;
                if (option.IsNear(OptionAt(first), OptionAt(last), reach))
                {
                    row[word] = BitsWhere(options.AsSpan(first, last - first + 1), other => other!.ConflictsWith(option));
                }
            }
        }

        return row;
    }

    private static ulong BitsWhere(ReadOnlySpan<SlotOption?> word, Func<SlotOption?, bool> condition)
    {
        var bits = 0UL;
        for (var index = 0; index < word.Length; index++)
        {
            if (condition(word[index]))
            {
                bits |= 1UL << index;
            }
        }

        return bits;
    }
}
