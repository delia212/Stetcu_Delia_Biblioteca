using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Services;
using System.Diagnostics;

public class ExperimentController : Controller
{
    private readonly string _connectionString;

    public ExperimentController(IConfiguration configuration)
    {
        _connectionString = configuration
            .GetConnectionString("ExperimentContext")
            ?? throw new InvalidOperationException(
                "ExperimentContext not found.");
    }

    public async Task<IActionResult> Index(int? pageNumber)
    {
        var counter = new QueryCounterInterceptor();

        var options = new DbContextOptionsBuilder<LibraryContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(counter)
            .Options;

        using var db = new LibraryContext(options);

        counter.Reset();
        var stopwatch = Stopwatch.StartNew();

        // C2 - Select
        var rows = await db.Book
            .AsNoTracking()
            .OrderBy(b => b.ID)
            .Take(10000)
            .Select(b => new BookListItem(
                b.ID,
                b.Title,
                b.Author != null
                    ? b.Author.FirstName + " " + b.Author.LastName
                    : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price,
                b.Orders.Count))
            .ToListAsync();

        stopwatch.Stop();

        ViewData["LoadingTime"] =
            stopwatch.Elapsed.TotalMilliseconds.ToString("F2");

        ViewData["QueryCount"] = counter.QueryCount;
        ViewData["Strategy"] = "C2 - Select";
        ViewData["TotalBooks"] = rows.Count;
        ViewData["ExperimentResults"] = EfCoreExperiment.Results;

        // Paginare in memorie
        const int pageSize = 6;
        int page = Math.Max(pageNumber ?? 1, 1);

        var items = rows
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var result = new PaginatedList<BookListItem>(
            items, rows.Count, page, pageSize);

        return View(result);
    }
}
