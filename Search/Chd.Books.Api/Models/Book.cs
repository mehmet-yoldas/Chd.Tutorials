using Chd.Common.Searching;

namespace Chd.Books.Api.Models;

public record Book(string Id, string Name, string Description, string Url, SearchLanguage Language);

public record BookState(string Status, int? Percent, string Detail, int Pages)
{
    public static readonly BookState Idle = new("idle", null, "Not downloaded yet.", 0);

    public bool Busy => Status is "downloading" or "indexing";
}

public record BookView(string Id, string Name, string Description, string Url, string Language, string Status, int? Percent, string Detail, int Pages);

public record Hadith(string Number, string Text);

public record PageContent(int Number, List<Hadith> Hadiths);

public record PageView(string Book, string BookName, int Page, int PageCount, List<Hadith> Hadiths);

public record SearchHit(string Book, string BookName, int Page, float Score, string Snippet);

public record SearchResult(string Language, int Total, List<SearchHit> Hits);

public class BookPage
{
    public string Book { get; set; } = "";

    public string BookName { get; set; } = "";

    public string Page { get; set; } = "";

    public string Text { get; set; } = "";
}
