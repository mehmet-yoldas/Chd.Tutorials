using System.Globalization;
using Chd.Searching;

namespace Chd.UnitTest.ElasticSearch;

public sealed class IndexerTests
{
    public class Document
    {
        public string Title { get; set; } = "";
        public decimal Price { get; set; }
        public double Weight { get; set; }
        public DateTime Date { get; set; }
        public DateOnly Day { get; set; }
    }

    [Fact]
    public void Search_ReturnsOriginalValues_WhenIndexedUnderTurkishCulture()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Chd.UnitTest", Guid.NewGuid().ToString("N"));
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUICulture = CultureInfo.CurrentUICulture;

        try
        {
            var culture = new CultureInfo("tr-TR");
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var indexer = new Indexer(directory);
            indexer.WriteIndex(new List<Document>
            {
                new Document
                {
                    Title = "Keyboard",
                    Price = 12.5m,
                    Weight = 12.5,
                    Date = new DateTime(2024, 3, 2),
                    Day = new DateOnly(2024, 3, 2)
                }
            }, deleteAll: true);

            var result = Assert.Single(indexer.Search<Document>("keyboard", nameof(Document.Title)));

            Assert.Equal(12.5m, result.Price);
            Assert.Equal(12.5, result.Weight);
            Assert.Equal(new DateTime(2024, 3, 2), result.Date);
            Assert.Equal(new DateOnly(2024, 3, 2), result.Day);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUICulture;

            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DictionarySearch_ReturnsResults_AndReleasesIndexFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Chd.UnitTest", Guid.NewGuid().ToString("N"));

        try
        {
            var indexer = new Indexer(directory);
            indexer.WriteIndex(new List<Document>
            {
                new Document { Title = "Keyboard", Price = 12.5m }
            }, deleteAll: true);

            var byName = Assert.Single(indexer.Search("keyboard", nameof(Document.Title)));
            var byExpression = Assert.Single(indexer.Search<Document>("keyboard", x => x.Title));

            Assert.Equal("Keyboard", byName[nameof(Document.Title)]);
            Assert.Equal("Keyboard", byExpression[nameof(Document.Title)]);

            Directory.Delete(directory, recursive: true);
            Assert.False(Directory.Exists(directory));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
