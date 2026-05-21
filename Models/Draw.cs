namespace TotoAnalyzer.Models;

public class Draw
{
    public int Year { get; set; }
    public int DrawNumber { get; set; }
    public int DrawingNumber { get; set; }
    public int[] Numbers { get; set; }

    public Draw(int year, int drawNumber, int drawingNumber, int[] numbers)
    {
        Year = year;
        DrawNumber = drawNumber;
        DrawingNumber = drawingNumber;
        Numbers = numbers;
    }
}
