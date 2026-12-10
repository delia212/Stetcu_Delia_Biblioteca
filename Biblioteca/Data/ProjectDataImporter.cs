using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using System.Globalization;

namespace Biblioteca.Data;

public static class ProjectDataImporter
{
    public static async Task ImportAsync(
        LibraryContext context, string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException(
                "Fisierul CSV nu a fost gasit.", filePath);

        var authors = (await context.Author.ToListAsync())
            .ToDictionary(a => (a.FirstName, a.LastName));

        var genres = (await context.Genre.ToListAsync())
            .ToDictionary(g => g.Name);

        var existingTitles = (await context.Book
            .Select(b => b.Title)
            .ToListAsync()).ToHashSet();

        var books = new List<Book>();

        //se creeaza obiectul care citeste fisierul
        using var parser = new TextFieldParser(filePath);

        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;

        // Sarim peste antetul fisierului CSV
        parser.ReadFields();

        while (!parser.EndOfData)
        {
            var fields = parser.ReadFields();

            if (fields == null || fields.Length != 7)
                continue;

            string title = fields[0];

            // Evitam importarea duplicatelor
            if (!existingTitles.Add(title))
                continue;

            var authorKey = (fields[1], fields[2]);

            if (!authors.TryGetValue(authorKey, out var author))
            {
                author = new Author
                {
                    FirstName = fields[1],
                    LastName = fields[2]
                };

                authors[authorKey] = author;
                context.Author.Add(author);
            }

            string genreName = fields[3];

            if (!genres.TryGetValue(genreName, out var genre))
            {
                genre = new Genre
                {
                    Name = genreName
                };

                genres[genreName] = genre;
                context.Genre.Add(genre);
            }

            books.Add(new Book
            {
                Title = title,
                Author = author,
                Genre = genre,
                Price = decimal.Parse(
                    fields[4], CultureInfo.InvariantCulture),
                Year = int.Parse(fields[5]),
                Description = fields[6]
            });
        }

        context.Book.AddRange(books);
        await context.SaveChangesAsync();

    }
}
