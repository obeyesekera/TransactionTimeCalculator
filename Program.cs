using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

class Program
{
    static void Main(string[] args)
    {
        // JSON file path
        string filePath = args.Length > 0
            ? args[0]
            : "statistics.json";

        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found: {filePath}");
            return;
        }

        try
        {
            string json = File.ReadAllText(filePath);

            using JsonDocument document = JsonDocument.Parse(json);

            // Match Number + Text only
            // Examples:
            // Include: 3 Scan Passport
            // Include: 7 Select Flight
            // Exclude: 3 Scan Passport 1 /api/...
            // Exclude: 0 Login-0
            string pattern = @"^\d+\s+[A-Za-z][A-Za-z ]*(?:-[A-Za-z]+)*$";

            var transactions = document.RootElement
                .EnumerateObject()
                .Select(item => item.Value)
                .Where(item =>
                    item.TryGetProperty("transaction", out var name) &&
                    name.ValueKind == JsonValueKind.String &&
                    Regex.IsMatch(name.GetString() ?? "", pattern) &&
                    item.TryGetProperty("meanResTime", out var time) &&
                    time.ValueKind == JsonValueKind.Number)
                .Select(item => new
                {
                    Transaction = item.GetProperty("transaction").GetString()!,
                    MeanResponseTime = item.GetProperty("meanResTime").GetDouble()
                })
                .OrderBy(item => item.Transaction, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Console.WriteLine();
            Console.WriteLine("TRANSACTION PERFORMANCE SUMMARY");
            Console.WriteLine(new string('-', 75));

            Console.WriteLine(
                $"{"Transaction",-45} {"Mean Response Time (ms)",25}");

            Console.WriteLine(new string('-', 75));

            foreach (var transaction in transactions)
            {
                Console.WriteLine(
                    $"{transaction.Transaction,-45} " +
                    $"{transaction.MeanResponseTime,25:N2}");
            }

            Console.WriteLine(new string('-', 75));

            // Calculate total transaction time
            double totalMilliseconds = transactions.Sum(
                transaction => transaction.MeanResponseTime);

            double totalSeconds = totalMilliseconds / 1000;
            double totalMinutes = totalSeconds / 60;

            TimeSpan duration = TimeSpan.FromMilliseconds(totalMilliseconds);

            Console.WriteLine();
            Console.WriteLine($"Total Transactions      : {transactions.Count}");
            Console.WriteLine($"Total Time (ms)         : {totalMilliseconds:N2}");
            Console.WriteLine($"Total Time (seconds)    : {totalSeconds:N2}");
            Console.WriteLine($"Total Time (minutes)    : {totalMinutes:N2}");

            Console.WriteLine(
                $"Total Transaction Time  : " +
                $"{(int)duration.TotalMinutes} minute(s) " +
                $"{duration.Seconds + duration.Milliseconds / 1000.0:N2} second(s)");

            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}