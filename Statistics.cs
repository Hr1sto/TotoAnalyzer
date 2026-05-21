using TotoAnalyzer.Models;

namespace TotoAnalyzer;

public class Statistics
{
    private IEnumerable<Draw> draws;

    public Statistics(IEnumerable<Draw> draws)
    {
        this.draws = draws;
    }

    public Dictionary<int, int> TopNNumbers(int n)
    {
        var allNumbers = draws.SelectMany(d => d.Numbers);
        var grouped = allNumbers.GroupBy(num => num);
        var counted = grouped.Select(g => new { Number = g.Key, Count = g.Count() });
        var sorted = counted
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Number)
            .Take(n);

        return sorted.ToDictionary(x => x.Number, x => x.Count);
    }

    public List<(int Num1, int Num2, int Count)> HotPairs(int n)
    {
        return draws
            .Select(d => d.Numbers.OrderBy(x => x).ToArray())
            .SelectMany(nums => nums.SelectMany((first, index) =>
                nums.Skip(index + 1).Select(second => (Num1: first, Num2: second))))
            .GroupBy(pair => pair)
            .Select(g => (g.Key.Num1, g.Key.Num2, Count: g.Count()))
            .OrderByDescending(pair => pair.Count)
            .ThenBy(pair => pair.Num1)
            .ThenBy(pair => pair.Num2)
            .Take(n)
            .ToList();
    }

    public Dictionary<string, int> DecadeDistribution()
    {
        var ranges = new[] { "1-10", "11-20", "21-30", "31-40", "41-49" };
        var counts = draws
            .SelectMany(d => d.Numbers)
            .GroupBy(num =>
            {
                if (num <= 10) return "1-10";
                if (num <= 20) return "11-20";
                if (num <= 30) return "21-30";
                if (num <= 40) return "31-40";
                return "41-49";
            })
            .ToDictionary(g => g.Key, g => g.Count());

        return ranges.ToDictionary(range => range, range => counts.GetValueOrDefault(range, 0));
    }

    public Dictionary<int, int> AllNumberFrequencies()
    {
        var counts = draws
            .SelectMany(d => d.Numbers)
            .GroupBy(num => num)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enumerable.Range(1, 49)
            .ToDictionary(num => num, num => counts.GetValueOrDefault(num, 0));
    }
}
