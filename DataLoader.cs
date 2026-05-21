using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using TotoAnalyzer.Models;

namespace TotoAnalyzer;

public class DataLoader
{
    private HttpClient httpClient;

    private static Regex numberRegex = new Regex(@"\d+");
    private static Regex columnSplit = new Regex(@"(?:\t+|\s{2,})");

    private static Regex structuredRegex = new Regex(
        @"(?<!\d)(?<draw>\d{1,3})\s*/\s*(?<year>\d{4})\s*,\s*[^\d:]{0,40}\s*(?<drawing>\d{1,2})\s*:\s*(?<numbers>(?:\d{1,2}\s+){5}\d{1,2})");

    public DataLoader()
    {
        httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 TotoAnalyzer/1.0");
        httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("bg-BG,bg;q=0.9,en;q=0.8");
    }

    public async Task<IEnumerable<Draw>> LoadAllDrawsAsync(Action<string>? progress = null)
    {
        var urlList = GetAllUrls();
        var allDraws = new List<Draw>();

        progress?.Invoke($"Намерени са {urlList.Count} файла за зареждане.");

        foreach (var entry in urlList.OrderBy(x => x.Year))
        {
            try
            {
                byte[] bytes = await httpClient.GetByteArrayAsync(entry.Url);
                var draws = ParseFile(bytes, entry);
                allDraws.AddRange(draws);
                progress?.Invoke($"{entry.Year}: {draws.Count} записа");
            }
            catch (Exception ex)
            {
                progress?.Invoke($"{entry.Year}: грешка - {ex.Message}");
            }
        }

        var seen = new HashSet<string>();
        var cleanDraws = new List<Draw>();

        foreach (var draw in allDraws)
        {
            if (!IsValidDraw(draw)) continue;

            string key = $"{draw.Year}_{draw.DrawNumber}_{draw.DrawingNumber}_{string.Join(",", draw.Numbers.OrderBy(x => x))}";
            if (!seen.Contains(key))
            {
                seen.Add(key);
                cleanDraws.Add(draw);
            }
        }

        return cleanDraws
            .OrderBy(d => d.Year)
            .ThenBy(d => d.DrawNumber)
            .ThenBy(d => d.DrawingNumber)
            .ToList();
    }

    private static List<YearFile> GetAllUrls()
    {
        var list = new List<YearFile>();

        for (int year = 1958; year <= 2004; year++)
            list.Add(new YearFile(year, $"https://info.toto.bg/content/files/stats-tiraji/649_{year % 100:00}.txt"));

        for (int year = 2005; year <= 2016; year++)
            list.Add(new YearFile(year, $"https://info.toto.bg/content/files/stats-tiraji/649_{year}.txt"));

        list.Add(new YearFile(2017, "https://info.toto.bg/content/files/2018/01/26/2a0952991d371ca5575a4d79e5c5e5d5.txt"));
        list.Add(new YearFile(2018, "https://info.toto.bg/content/files/2019/02/16/be9d1b15257f53cd749db1e501b01180.txt"));
        list.Add(new YearFile(2019, "https://info.toto.bg/content/files/2020/01/04/149bdb98aa8426faf31b8b57fde4c5eb.txt"));
        list.Add(new YearFile(2020, "https://info.toto.bg/content/files/2021/01/09/8241c0de420163c1fcfd616689d1fa33.txt"));
        list.Add(new YearFile(2021, "https://info.toto.bg/content/files/2022/01/02/b72d0cbe449bcc17ec8ecb19ee82233a.docx"));
        list.Add(new YearFile(2022, "https://info.toto.bg/content/files/2023/01/11/5f8be78ee5e2ceb7839cefe22b7d2f1b.docx"));
        list.Add(new YearFile(2023, "https://info.toto.bg/content/files/2024/01/08/c6283cfbdeb917bb3ba894cc38b24728.docx"));
        list.Add(new YearFile(2024, "https://info.toto.bg/content/files/2025/01/06/ea7643fc1635991fe4548cf57b3cf994.docx"));
        list.Add(new YearFile(2025, "https://info.toto.bg/content/files/2026/01/07/5026e066d4883844db5c8ab602e38858.docx"));

        return list;
    }

    private List<Draw> ParseFile(byte[] bytes, YearFile file)
    {
        if (file.Url.EndsWith(".docx"))
            return ParseDocx(bytes, file.Year);

        return ParseText(DecodeText(bytes), file.Year);
    }

    private static string DecodeText(byte[] bytes)
    {
        string text = Encoding.UTF8.GetString(bytes);
        if (text.Contains('�'))
            text = Encoding.GetEncoding(1251).GetString(bytes);
        return text;
    }

    private List<Draw> ParseDocx(byte[] bytes, int year)
    {
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        var entry = archive.GetEntry("word/document.xml");
        if (entry == null) return new List<Draw>();

        using var reader = entry.Open();
        var document = XDocument.Load(reader);

        var textParts = document.Descendants()
            .Where(e => e.Name.LocalName == "t")
            .Select(e => e.Value);

        string fullText = string.Join(" ", textParts);

        return ParseStructuredDraws(fullText, year);
    }

    private List<Draw> ParseText(string text, int year)
    {
        var structured = ParseStructuredDraws(text, year);
        if (structured.Count > 0)
            return structured;

        var draws = new List<Draw>();
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;

            var columns = columnSplit.Split(line)
                .Select(c => c.Trim())
                .Where(c => c.Length > 0)
                .ToList();

            if (columns.Count == 0) continue;

            int drawNumber = -1;
            int drawingNumber = 1;
            int startIndex = 0;
            var firstNums = ExtractNumbers(columns[0]);

            if (firstNums.Count == 1 && columns.Count > 1)
            {
                drawNumber = firstNums[0];
                startIndex = 1;
            }

            for (int i = startIndex; i < columns.Count; i++)
            {
                var nums = ExtractNumbers(columns[i]);
                if (nums.Count < 6) continue;

                int[] drawNums;
                if (nums.Count >= 7 && (i == startIndex || nums[0] > 49))
                {
                    drawNumber = nums[0];
                    drawNums = nums.Skip(1).Take(6).ToArray();
                }
                else
                {
                    drawNums = nums.Take(6).ToArray();
                }

                var draw = new Draw(year, drawNumber < 0 ? 0 : drawNumber, drawingNumber, drawNums);
                if (IsValidDraw(draw))
                {
                    draws.Add(draw);
                    drawingNumber++;
                }
            }
        }

        return draws;
    }

    private List<Draw> ParseStructuredDraws(string text, int fallbackYear)
    {
        var result = new List<Draw>();
        var matches = structuredRegex.Matches(text);

        foreach (Match m in matches)
        {
            int year = int.Parse(m.Groups["year"].Value);
            if (year == 0) year = fallbackYear;

            var nums = ExtractNumbers(m.Groups["numbers"].Value).Take(6).ToArray();
            var draw = new Draw(
                year,
                int.Parse(m.Groups["draw"].Value),
                int.Parse(m.Groups["drawing"].Value),
                nums);

            if (IsValidDraw(draw))
                result.Add(draw);
        }

        return result;
    }

    private List<int> ExtractNumbers(string text)
    {
        var result = new List<int>();
        foreach (Match m in numberRegex.Matches(text))
            result.Add(int.Parse(m.Value));
        return result;
    }

    private static bool IsValidDraw(Draw draw)
    {
        if (draw.Numbers.Length != 6) return false;

        foreach (int num in draw.Numbers)
        {
            if (num < 1 || num > 49) return false;
        }

        if (draw.Numbers.Distinct().Count() != 6) return false;

        return true;
    }

    private class YearFile
    {
        public int Year { get; }
        public string Url { get; }

        public YearFile(int year, string url)
        {
            Year = year;
            Url = url;
        }
    }
}
