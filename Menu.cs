using TotoAnalyzer.Models;

namespace TotoAnalyzer;

public class Menu
{
    private List<Draw> allDraws = new List<Draw>();
    private List<Draw> filteredDraws = new List<Draw>();
    private bool periodSelected = false;
    private int fromYear;
    private int toYear;

    public async Task RunAsync()
    {
        await LoadData();

        bool running = true;
        while (running)
        {
            ShowMenu();
            string? choice = Console.ReadLine()?.Trim();

            if (choice == "1")
                SelectPeriod();
            else if (choice == "2")
                ShowTopNumbers();
            else if (choice == "3")
                ShowHotPairs();
            else if (choice == "4")
                ShowDecadeDistribution();
            else if (choice == "0")
            {
                Console.WriteLine("\n  Довиждане!");
                running = false;
            }
            else if (choice == null)
                running = false;
            else
            {
                ShowError("Невалиден избор. Въведете число от 0 до 4.");
                WaitKey();
            }
        }
    }

    private async Task LoadData()
    {
        ClearScreen();
        ShowBanner();
        Console.WriteLine("\n  Зареждане на реални исторически данни от info.toto.bg...\n");

        var loader = new DataLoader();
        allDraws = (await loader.LoadAllDrawsAsync(ShowProgress)).ToList();

        Console.WriteLine();

        if (allDraws.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  Не са заредени данни. Проверете интернет връзката.");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  Успешно: заредени са {allDraws.Count} записа ({allDraws.Min(d => d.Year)}-{allDraws.Max(d => d.Year)}).");
        }

        Console.ResetColor();
        WaitKey();
    }

    private void ShowMenu()
    {
        ClearScreen();
        ShowBanner();

        if (periodSelected)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  Период: {fromYear}-{toYear} ({filteredDraws.Count} записа)");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            string extra = allDraws.Count > 0 ? $" общо {allDraws.Count} записа" : "";
            Console.WriteLine($"  Период: не е избран{extra}");
        }
        Console.ResetColor();

        Console.WriteLine("  ============================================");
        Console.WriteLine("   [1] Избери период (от година - до година)");
        Console.WriteLine("   [2] Топ N най-чести числа");
        Console.WriteLine("   [3] Горещи двойки");
        Console.WriteLine("   [4] Разпределение по десетици");
        Console.WriteLine();
        Console.WriteLine("   [0] Изход");
        Console.WriteLine("  ============================================");
        Console.Write("   Избор: ");
    }

    private void SelectPeriod()
    {
        if (allDraws.Count == 0)
        {
            ShowError("Данните не са заредени успешно.");
            WaitKey();
            return;
        }

        int minYear = allDraws.Min(d => d.Year);
        int maxYear = allDraws.Max(d => d.Year);

        ClearScreen();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  Налични години: {minYear}-{maxYear}");
        Console.ResetColor();

        fromYear = ReadYear($"\n  От година ({minYear}-{maxYear}): ", minYear, maxYear, minYear);
        toYear = ReadYear($"  До година ({fromYear}-{maxYear}): ", fromYear, maxYear, maxYear);

        filteredDraws = new List<Draw>();
        foreach (var draw in allDraws)
        {
            if (draw.Year >= fromYear && draw.Year <= toYear)
                filteredDraws.Add(draw);
        }

        periodSelected = true;

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n  Успешно: избран период {fromYear}-{toYear}. Намерени {filteredDraws.Count} записа.");
        Console.ResetColor();
        WaitKey();
    }

    private void ShowTopNumbers()
    {
        if (!CheckPeriod()) return;

        int? n = ReadInt("\n  Колко числа да се покажат? (1-49): ", 1, 49);
        if (n == null) return;

        var stats = new Statistics(filteredDraws);
        ClearScreen();

        Console.WriteLine($"\n  Описание: Топ {n} най-често изтегляни числа за периода {fromYear}-{toYear}.");
        Visualizer.DrawBarChart(stats.TopNNumbers(n.Value), $"Топ {n} числа ({fromYear}-{toYear})");

        Console.WriteLine("\n  Описание: Топлинна карта 7x7. Червено = горни 30%, жълто = средни 40%, циан = долни 30%.");
        Visualizer.DrawHeatMap(stats.AllNumberFrequencies(), $"Топлинна карта ({fromYear}-{toYear})");

        WaitKey();
    }

    private void ShowHotPairs()
    {
        if (!CheckPeriod()) return;

        int? n = ReadInt("\n  Колко двойки да се покажат? (1-50): ", 1, 50);
        if (n == null) return;

        var stats = new Statistics(filteredDraws);
        var pairs = stats.HotPairs(n.Value);

        ClearScreen();
        Console.WriteLine($"\n  Описание: Топ {n} двойки числа, които най-често са изтегляни заедно.");
        Console.WriteLine("  --------------------------------------");
        Console.WriteLine($"  {"#",3} {"Двойка",12} {"Брой",8}");
        Console.WriteLine("  --------------------------------------");

        for (int i = 0; i < pairs.Count; i++)
        {
            var p = pairs[i];
            Console.WriteLine($"  {i + 1,3} ({p.Num1,2}, {p.Num2,2}) {p.Count,8}");
        }

        Console.WriteLine("  --------------------------------------");
        WaitKey();
    }

    private void ShowDecadeDistribution()
    {
        if (!CheckPeriod()) return;

        var stats = new Statistics(filteredDraws);
        var dist = stats.DecadeDistribution();

        ClearScreen();
        Console.WriteLine($"\n  Описание: Общ брой изтегляния по диапазони за периода {fromYear}-{toYear}.");
        Console.WriteLine("  ----------------------");
        Console.WriteLine($"  {"Диапазон",-10} {"Брой",8}");
        Console.WriteLine("  ----------------------");

        foreach (var pair in dist)
            Console.WriteLine($"  {pair.Key,-10} {pair.Value,8}");

        Console.WriteLine("  ----------------------");
        WaitKey();
    }

    private bool CheckPeriod()
    {
        if (periodSelected) return true;

        ShowError("Първо изберете период с опция [1].");
        WaitKey();
        return false;
    }

    private static int? ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();

            if (input == null) return null;

            if (int.TryParse(input, out int val) && val >= min && val <= max)
                return val;

            ShowError($"Въведете число между {min} и {max}.");
        }
    }

    private static int ReadYear(string prompt, int min, int max, int defaultVal)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();

            if (input == null) return defaultVal;

            if (int.TryParse(input, out int year) && year >= min && year <= max)
                return year;

            ShowError($"Въведете валидна година ({min}-{max}).");
        }
    }

    private static void ShowProgress(string msg)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  {msg}");
        Console.ResetColor();
    }

    private static void ShowError(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n  Грешка: {msg}");
        Console.ResetColor();
    }

    private static void WaitKey()
    {
        if (Console.IsInputRedirected) return;
        Console.WriteLine("\n  Натиснете произволен клавиш...");
        Console.ReadKey(true);
    }

    private static void ShowBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ============================================");
        Console.WriteLine("              ТОТО АНАЛИЗАТОР");
        Console.WriteLine("  ============================================");
        Console.ResetColor();
    }

    private static void ClearScreen()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
    }
}
