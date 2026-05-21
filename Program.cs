using System.Text;
using TotoAnalyzer;

class Program
{
    static async Task Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.Title = "ТОТО АНАЛИЗАТОР";

        Menu menu = new Menu();
        await menu.RunAsync();
    }
}
