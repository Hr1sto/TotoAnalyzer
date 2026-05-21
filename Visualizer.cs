namespace TotoAnalyzer;

public static class Visualizer
{
    private const int MAX_BAR_WIDTH = 30;
    private const string LINE = "------------------------------------------------------------";

    public static void DrawBarChart(Dictionary<int, int> data, string title)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(title);
        Console.ResetColor();
        Console.WriteLine(LINE);

        if (data.Count == 0)
        {
            Console.WriteLine("Няма данни за избрания период.");
            Console.WriteLine(LINE);
            return;
        }

        int maxCount = data.Values.Max();

        foreach (var pair in data)
        {
            int barLen = 0;
            if (maxCount > 0)
                barLen = (int)Math.Round((double)pair.Value / maxCount * MAX_BAR_WIDTH);

            Console.Write($"{pair.Key,2} | ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(new string('#', barLen).PadRight(MAX_BAR_WIDTH));
            Console.ResetColor();
            Console.WriteLine($" {pair.Value}");
        }

        Console.WriteLine(LINE);
    }

    public static void DrawHeatMap(Dictionary<int, int> frequencies, string title)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(title);
        Console.ResetColor();
        Console.WriteLine(LINE);

        var sorted = frequencies.OrderByDescending(x => x.Value).ThenBy(x => x.Key).ToList();
        var ranks = new Dictionary<int, int>();
        for (int i = 0; i < sorted.Count; i++)
            ranks[sorted[i].Key] = i + 1;

        int hotLimit = (int)Math.Ceiling(49 * 0.30);
        int neutralLimit = hotLimit + (int)Math.Round(49 * 0.40);

        for (int row = 0; row < 7; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                int num = row * 7 + col + 1;
                int rank = ranks.ContainsKey(num) ? ranks[num] : 49;

                if (rank <= hotLimit)
                    Console.ForegroundColor = ConsoleColor.Red;
                else if (rank <= neutralLimit)
                    Console.ForegroundColor = ConsoleColor.Yellow;
                else
                    Console.ForegroundColor = ConsoleColor.Cyan;

                Console.Write($"{num,3} ");
            }
            Console.ResetColor();
            Console.WriteLine();
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Write("Горещи горни 30%  ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("Неутрални средни 40%  ");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("Студени долни 30%");
        Console.ResetColor();
        Console.WriteLine();
        Console.WriteLine(LINE);
    }
}
