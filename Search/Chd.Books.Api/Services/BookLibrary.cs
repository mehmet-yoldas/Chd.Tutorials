using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Chd.Books.Api.Models;
using Chd.Common.Searching;

namespace Chd.Books.Api.Services;

public class BookLibrary
{
    public const int HadithsPerPage = 10;
    private const int PagesPerBatch = 25;
    private const int MaxHits = 200;

    public static readonly SearchLanguage[] Languages = [SearchLanguage.English, SearchLanguage.Turkish];

    public static readonly Book[] Books =
    [
        new("bukhari", "Sahih-i Buhari",
            "Imam Bukhari's Sahih, the most widely cited hadith collection. Full Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-bukhari.json", SearchLanguage.Turkish),
        new("muslim", "Sahih-i Müslim",
            "Imam Muslim's Sahih, the second of the two Sahih collections. Full Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-muslim.json", SearchLanguage.Turkish),
        new("abudawud", "Sünen-i Ebu Davud",
            "Abu Dawud's Sunan, arranged by the chapters of fiqh. Full Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-abudawud.json", SearchLanguage.Turkish),
        new("tirmidhi", "Sünen-i Tirmizi",
            "Imam Tirmidhi's Sunan, known for grading each hadith it records. Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-tirmidhi.json", SearchLanguage.Turkish),
        new("nasai", "Sünen-i Nesai",
            "Imam Nasai's Sunan, valued for its strict choice of narrators. Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nasai.json", SearchLanguage.Turkish),
        new("ibnmajah", "Sünen-i İbn Mace",
            "Ibn Majah's Sunan, the sixth of the six major collections. Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-ibnmajah.json", SearchLanguage.Turkish),
        new("malik", "Muvatta İmam Malik",
            "Imam Malik's Muwatta, one of the earliest hadith compilations, with the practice of Medina. Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-malik.json", SearchLanguage.Turkish),
        new("nawawi", "Kırk Hadis / Nevevi",
            "Imam Nawawi's Forty Hadith, a short collection of the core teachings. Turkish text.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nawawi.json", SearchLanguage.Turkish),
        new("eng-bukhari", "Sahih al-Bukhari",
            "Imam Bukhari's Sahih in English, the most widely cited hadith collection.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-bukhari.json", SearchLanguage.English),
        new("eng-muslim", "Sahih Muslim",
            "Imam Muslim's Sahih in English, the second of the two Sahih collections.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-muslim.json", SearchLanguage.English),
        new("eng-abudawud", "Sunan Abu Dawud",
            "Abu Dawud's Sunan in English, arranged by the chapters of fiqh.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-abudawud.json", SearchLanguage.English),
        new("eng-tirmidhi", "Jami at-Tirmidhi",
            "Imam Tirmidhi's collection in English, known for grading each hadith it records.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-tirmidhi.json", SearchLanguage.English),
        new("eng-nasai", "Sunan an-Nasai",
            "Imam Nasai's Sunan in English, valued for its strict choice of narrators.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-nasai.json", SearchLanguage.English),
        new("eng-ibnmajah", "Sunan Ibn Majah",
            "Ibn Majah's Sunan in English, the sixth of the six major collections.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-ibnmajah.json", SearchLanguage.English),
        new("eng-malik", "Muwatta Malik",
            "Imam Malik's Muwatta in English, one of the earliest compilations, with the practice of Medina.",
            "https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-malik.json", SearchLanguage.English),
    ];

    private readonly IHttpClientFactory _http;
    private readonly ILogger<BookLibrary> _logger;
    private readonly string _root;
    private readonly ConcurrentDictionary<string, BookState> _states = new();
    private readonly ConcurrentDictionary<string, List<PageContent>> _pages = new();

    public BookLibrary(IHttpClientFactory http, IWebHostEnvironment environment, ILogger<BookLibrary> logger)
    {
        _http = http;
        _logger = logger;
        _root = Path.Combine(environment.ContentRootPath, "data");

        foreach (var book in Books)
        {
            var pages = IsIndexedIn(book.Id, book.Language) ? LoadPages(book.Id) : null;
            _states[book.Id] = pages == null ? BookState.Idle : Ready(pages);
        }
    }

    public IEnumerable<BookView> List() =>
        Books.Select(book =>
        {
            var state = _states[book.Id];
            return new BookView(book.Id, book.Name, book.Description, book.Url, book.Language.ToString(), state.Status, state.Percent, state.Detail, state.Pages);
        });

    public bool Exists(string id) => Books.Any(book => book.Id == id);

    public bool StartIndexing(string id)
    {
        var book = Books.Single(item => item.Id == id);
        var current = _states[id];
        if (current.Busy || !_states.TryUpdate(id, new BookState("downloading", 0, "Connecting", 0), current))
            return false;

        _ = Task.Run(() => DownloadAndIndex(book));
        return true;
    }

    public PageView? GetPage(string id, int number)
    {
        var book = Books.FirstOrDefault(item => item.Id == id);
        if (book == null || !_pages.TryGetValue(id, out var pages) || number < 1 || number > pages.Count)
            return null;

        return new PageView(book.Id, book.Name, number, pages.Count, pages[number - 1].Hadiths);
    }

    public SearchResult Search(string query, SearchLanguage language)
    {
        var hits = new List<SearchHit>();
        foreach (var book in Books.Where(item => item.Language == language && _states[item.Id].Status == "ready"))
        {
            var found = new Indexer(IndexDirectory(book.Id)).Search<BookPage>(query, language, page => page.Text);
            hits.AddRange(found.Select(item => new SearchHit(
                book.Id,
                book.Name,
                int.Parse(item[nameof(BookPage.Page)], CultureInfo.InvariantCulture),
                float.Parse(item["Score"], CultureInfo.CurrentCulture),
                Snippet(item[nameof(BookPage.Text)], query, language))));
        }

        var ordered = hits
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => Array.FindIndex(Books, book => book.Id == hit.Book))
            .ThenBy(hit => hit.Page)
            .Take(MaxHits)
            .ToList();
        return new SearchResult(language.ToString(), hits.Count, ordered);
    }

    private async Task DownloadAndIndex(Book book)
    {
        try
        {
            if (File.Exists(ReadyFile(book.Id)))
                File.Delete(ReadyFile(book.Id));
            var json = await Download(book);

            _states[book.Id] = new BookState("indexing", 0, "Splitting into pages", 0);
            var pages = Paginate(json);
            Directory.CreateDirectory(BookDirectory(book.Id));
            await File.WriteAllBytesAsync(PagesFile(book.Id), JsonSerializer.SerializeToUtf8Bytes(pages));
            _pages[book.Id] = pages;

            var indexer = new Indexer(IndexDirectory(book.Id));
            for (var start = 0; start < pages.Count; start += PagesPerBatch)
            {
                var batch = pages.Skip(start).Take(PagesPerBatch).Select(page => new BookPage
                {
                    Book = book.Id,
                    BookName = book.Name,
                    Page = page.Number.ToString(CultureInfo.InvariantCulture),
                    Text = string.Join("\n\n", page.Hadiths.Select(hadith => hadith.Text)),
                }).ToList();
                indexer.WriteIndex(batch, deleteAll: start == 0, book.Language);

                var done = Math.Min(start + PagesPerBatch, pages.Count);
                _states[book.Id] = new BookState("indexing", done * 100 / pages.Count, $"{done} of {pages.Count} pages", done);
            }

            await File.WriteAllTextAsync(ReadyFile(book.Id), book.Language.ToString());
            _states[book.Id] = Ready(pages);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Indexing {Book} failed", book.Id);
            _states[book.Id] = new BookState("failed", null, exception.Message, 0);
        }
    }

    private async Task<byte[]> Download(Book book)
    {
        using var client = _http.CreateClient();
        using var response = await client.GetAsync(book.Url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? SizeFromETag(response.Headers.ETag?.Tag);
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk)) > 0)
        {
            buffer.Write(chunk, 0, read);
            var percent = total > 0 ? (int)Math.Min(99, buffer.Length * 100 / total.Value) : (int?)null;
            var detail = total > 0
                ? $"{Megabytes(buffer.Length)} of {Megabytes(total.Value)}"
                : Megabytes(buffer.Length);
            _states[book.Id] = new BookState("downloading", percent, detail, 0);
        }

        _states[book.Id] = new BookState("downloading", 100, Megabytes(buffer.Length), 0);
        return buffer.ToArray();
    }

    // jsDelivr streams chunked without Content-Length; its ETag starts with the byte size in hex.
    private static long? SizeFromETag(string? tag)
    {
        var value = tag?.Trim('"').Split('-')[0];
        return long.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var size) && size > 0 ? size : null;
    }

    private static List<PageContent> Paginate(byte[] json)
    {
        using var document = JsonDocument.Parse(json);
        var hadiths = document.RootElement.GetProperty("hadiths").EnumerateArray()
            .Select(item => new Hadith(
                item.GetProperty("hadithnumber").GetRawText(),
                item.GetProperty("text").GetString()?.Trim() ?? ""))
            .Where(hadith => hadith.Text.Length > 0)
            .ToList();

        return hadiths.Chunk(HadithsPerPage)
            .Select((chunk, index) => new PageContent(index + 1, chunk.ToList()))
            .ToList();
    }

    private static string Snippet(string text, string query, SearchLanguage language)
    {
        var compare = CultureInfo.GetCultureInfo(language == SearchLanguage.Turkish ? "tr-TR" : "en-US").CompareInfo;
        var position = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => compare.IndexOf(text, word, CompareOptions.IgnoreCase))
            .Where(index => index >= 0)
            .DefaultIfEmpty(0)
            .Min();

        var start = Math.Max(0, position - 90);
        var length = Math.Min(240, text.Length - start);
        var snippet = text.Substring(start, length).Replace("\n\n", " ");
        return (start > 0 ? "…" : "") + snippet + (start + length < text.Length ? "…" : "");
    }

    private BookState Ready(List<PageContent> pages)
    {
        var hadiths = pages.Sum(page => page.Hadiths.Count);
        return new BookState("ready", 100, string.Create(CultureInfo.InvariantCulture, $"{pages.Count:N0} pages, {hadiths:N0} hadiths"), pages.Count);
    }

    // An index must be searched with the analyzer it was written with.
    private bool IsIndexedIn(string id, SearchLanguage language) =>
        File.Exists(ReadyFile(id)) && File.ReadAllText(ReadyFile(id)).Trim() == language.ToString();

    private List<PageContent>? LoadPages(string id)
    {
        try
        {
            var pages = JsonSerializer.Deserialize<List<PageContent>>(File.ReadAllBytes(PagesFile(id)));
            if (pages == null || pages.Count == 0)
                return null;
            _pages[id] = pages;
            return pages;
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            _logger.LogWarning(exception, "Pages of {Book} could not be read", id);
            return null;
        }
    }

    private static string Megabytes(long bytes) => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024d / 1024d:0.0} MB");

    private string BookDirectory(string id) => Path.Combine(_root, id);

    private string IndexDirectory(string id) => Path.Combine(_root, id, "index");

    private string PagesFile(string id) => Path.Combine(_root, id, "pages.json");

    private string ReadyFile(string id) => Path.Combine(_root, id, "ready");
}
