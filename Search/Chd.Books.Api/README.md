# Book search

This demo shows [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) running full-text search over more than 6,500 pages in two languages without a search server. Eight Turkish and seven English hadith collections are downloaded with live progress, split into pages of 10 hadiths, and written to a Lucene index on disk with the analyzer of their language. A search finds every page that contains the word, shows the book and the page number, and lets you move page by page or result by result. The screen requires no login.

The book cards sit in a scrolling column on the left, under a **Turkish** and an **English** tab. Indexed books are blue; books still to download or index are green. Next to the search box, a language list chooses which books are searched and which analyzer reads the search text. Switching the tab sets the search language as well.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **8**. Docker is not required.

| What | Address |
|---|---|
| Book search | http://localhost:3357 |
| API | http://localhost:3356 |

## The books

**Turkish tab**

| Book | Source | Pages | Hadiths |
|---|---|---|---|
| Sahih-i Buhari | [tur-bukhari.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-bukhari.json) | 753 | 7,521 |
| Sahih-i Müslim | [tur-muslim.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-muslim.json) | 738 | 7,380 |
| Sünen-i Ebu Davud | [tur-abudawud.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-abudawud.json) | 527 | 5,266 |
| Sünen-i Tirmizi | [tur-tirmidhi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-tirmidhi.json) | 377 | 3,769 |
| Sünen-i Nesai | [tur-nasai.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nasai.json) | 63 | 629 |
| Sünen-i İbn Mace | [tur-ibnmajah.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-ibnmajah.json) | 432 | 4,319 |
| Muvatta İmam Malik | [tur-malik.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-malik.json) | 156 | 1,558 |
| Kırk Hadis / Nevevi | [tur-nawawi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nawawi.json) | 5 | 42 |
| **Total** | | **3,051** | **30,484** |

**English tab**

| Book | Source | Pages | Hadiths |
|---|---|---|---|
| Sahih al-Bukhari | [eng-bukhari.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-bukhari.json) | 758 | 7,580 |
| Sahih Muslim | [eng-muslim.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-muslim.json) | 736 | 7,360 |
| Sunan Abu Dawud | [eng-abudawud.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-abudawud.json) | 528 | 5,272 |
| Jami at-Tirmidhi | [eng-tirmidhi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-tirmidhi.json) | 393 | 3,926 |
| Sunan an-Nasai | [eng-nasai.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-nasai.json) | 568 | 5,679 |
| Sunan Ibn Majah | [eng-ibnmajah.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-ibnmajah.json) | 434 | 4,340 |
| Muwatta Malik | [eng-malik.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-malik.json) | 182 | 1,818 |
| **Total** | | **3,599** | **35,975** |

A page is 10 consecutive hadiths with text, in the order of the source.

## What the screen runs

**Download and index** runs in the background, and the card shows each step with a percentage:

| Step | What happens |
|---|---|
| Downloading | The JSON streams from jsDelivr. The size comes from the ETag, so the percentage is real even though the response has no `Content-Length` |
| Indexing | Pages are written in batches of 25 with `indexer.WriteIndex(batch, deleteAll: first, book.Language)`; the percentage is pages written out of the total |
| Indexed | The book is searchable and stays searchable after a restart |

Each book has its own index folder, so you can search the indexed books while another one is still downloading or indexing. All fifteen books can be indexed at the same time.

The indexed type is a plain class. Every property becomes a stored, searchable field:

```csharp
public class BookPage
{
    public string Book { get; set; } = "";
    public string BookName { get; set; } = "";
    public string Page { get; set; } = "";
    public string Text { get; set; } = "";
}
```

**Search** sends the chosen language with the text, `GET /api/search?q=prayer&language=English`. Without a language the search runs in English, and calls the library once per indexed book of that language:

```csharp
new Indexer(IndexDirectory(book.Id)).Search<BookPage>(query, language, page => page.Text);
```

Each book is indexed and searched with the analyzer of its language:

| Language | What the analyzer does |
|---|---|
| Turkish | Lowercases with Turkish rules, so `ilim` finds *İlim* and `ışık` finds *Işık*. Common words such as *ve* and *bir* stay out of the index |
| English | Lowercases and leaves common words such as *the*, *and*, and *of* out of the index |

The `ready` file of each book records the index language; a book indexed with another language shows green until it is indexed again.

The search matches by prefix, so `namaz` also finds *namazı* and *namazını*. Several words find pages that contain any of them. Every hit returns the stored `Book`, `BookName`, `Page`, and `Text`, so the result list shows the source and a snippet straight from the index. Prefix matches all get the same score, so hits are listed by book and page.

| Button | What it does |
|---|---|
| Turkish / English tab | Shows the books of that language and sets the search language |
| Language list | Chooses the books to search and the analyzer for the search text |
| Result in the list | Opens that page and scrolls to the first match |
| Previous page / Next page | Moves through the book, outside the results as well |
| Previous result / Next result | Jumps to the previous or next page in the result list |

The source line above the page reads, for example, *Source: Sahih-i Buhari, page 4 of 753 · result 1 of 153*.

## Where the data lives

`Search/Chd.Books.Api/data/{book}/` holds `pages.json` for the reader and `index/` for Lucene. Delete the `data` folder to start from an empty library. **Download and index again** rebuilds one book.

## Run it yourself

```bash
cd Search/Chd.Books.Api
dotnet run --urls http://localhost:3356
```

In another terminal:

```bash
npm run dev --prefix Search/chd.books.web
```
