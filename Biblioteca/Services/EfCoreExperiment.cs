using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Biblioteca.Services;

public static class EfCoreExperiment
{
    public record ExperimentResult(
        string Strategy,
        double AverageTime,
        double QueryCount);

    public static List<ExperimentResult> Results { get; } = new();

    public static async Task RunAsync(string connectionString)
    {
        Results.Clear();

        var counter = new QueryCounterInterceptor();

        var options = new DbContextOptionsBuilder<LibraryContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(counter)
            .Options;

        Console.WriteLine("\n PROIECT - INTREBAREA 6 ");

        foreach (int volume in new[] { 10000 })
        {
            Console.WriteLine($"\nVolum: {volume} carti");

            foreach (string config in new[] { "C1", "C2", "C3" })
            {
                // Rulare initiala
                using (var db = new LibraryContext(options))
                {
                    await LoadAsync(db, config, volume); // apelez metoda care executa strategia curenta
                }

                double totalTime = 0;
                int totalQueries = 0;

                for (int i = 0; i < 5; i++)
                {
                    using var db = new LibraryContext(options);

                    counter.Reset();

                    var stopwatch = Stopwatch.StartNew();

                    var rows = await LoadAsync(db, config, volume);

                    stopwatch.Stop();

                    totalTime += stopwatch.Elapsed.TotalMilliseconds;
                    totalQueries += counter.QueryCount;
                }

                double averageTime = totalTime / 5;
                double averageQueries = totalQueries / 5.0;

                string strategy = config switch
                {
                    "C1" => "C1 - Include",
                    "C2" => "C2 - Select",
                    "C3" => "C3 - AsSplitQuery",
                    _ => config
                };

                // Salvarea rezultatelor
                Results.Add(new ExperimentResult(
                    strategy,
                    averageTime,
                    averageQueries));

                Console.WriteLine(
                    $"{strategy}: Timp mediu = {averageTime:F2} ms, " +
                    $"Interogari = {averageQueries:F0}");
            }
        }
    }

    private static async Task<List<BookListItem>> LoadAsync(
        LibraryContext db, string config, int volume)
    {
        var query = db.Book //accesez entitatea book din baza de date
            .AsNoTracking()
            .OrderBy(b => b.ID)
            .Take(volume);

        // C2 - Select
        if (config == "C2")
        {
            return await query.Select(b => new BookListItem(
                b.ID,
                b.Title,
                b.Author != null
                    ? b.Author.FirstName + " " + b.Author.LastName
                    : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price,
                b.Orders.Count
            )).ToListAsync(); 
        }

        // C1 - Include / C3 - AsSplitQuery
        var included = query
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders);

        var books = config == "C3"
            ? await included.AsSplitQuery().ToListAsync()
            : await included.AsSingleQuery().ToListAsync();

        return books.Select(b => new BookListItem(
            b.ID,
            b.Title,
            b.Author != null
                ? b.Author.FirstName + " " + b.Author.LastName
                : "",
            b.Genre != null ? b.Genre.Name : "",
            b.Price,
            b.Orders.Count
        )).ToList();
    }
}
