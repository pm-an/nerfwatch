namespace SlackWater.Domain.DayPlanning;

/// <summary>The prices of one thing that serves one ship at a time, for points in time that lie one step apart.</summary>
internal sealed class PriceTrack(int length)
{
    private readonly double[] _prices = new double[length];
    private readonly double[] _best = new double[length];
    private readonly double[] _direction = new double[length];
    private readonly int[] _useChanges = new int[length + 1];

    /// <summary>For every point the sum of the prices before it, and at the end the sum of them all.</summary>
    public readonly double[] Totals = new double[length + 1];

    public void Use(int from, int to)
    {
        _useChanges[from]++;
        _useChanges[to]--;
    }

    public void Remember() => _prices.CopyTo(_best, 0);

    public void Recall()
    {
        _best.CopyTo(_prices, 0);
        AddUp();
    }

    /// <summary>Points the prices to where use exceeds one ship, forgets the use and returns the squared slope.</summary>
    public double UpdateDirection(double momentum)
    {
        var slope = 0.0;
        var use = 0;
        for (var i = 0; i < _prices.Length; i++)
        {
            use += _useChanges[i];
            var direction = (momentum * _direction[i]) + use - 1;
            if (direction < 0 && _prices[i] <= 0)
            {
                direction = 0;
            }

            _direction[i] = direction;
            slope += direction * direction;
        }

        Array.Clear(_useChanges);
        return slope;
    }

    public void Move(double distance)
    {
        for (var i = 0; i < _prices.Length; i++)
        {
            _prices[i] = Math.Max(0, _prices[i] + (distance * _direction[i]));
        }

        AddUp();
    }

    private void AddUp()
    {
        var total = 0.0;
        for (var i = 0; i < _prices.Length; i++)
        {
            Totals[i] = total;
            total += _prices[i];
        }

        Totals[^1] = total;
    }
}
