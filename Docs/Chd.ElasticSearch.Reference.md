# Chd.ElasticSearch Reference

Detailed reference for [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch/). The package README covers installation and the main ways to index and search objects.

## Contents

- [About](#about)
- [Installation](#installation)
- [Usage](#usage)
- [API Reference](#api-reference)
- [Notes](#notes)
- [Comparison to Lucene.NET](#comparison-to-lucenenet)
- [Tutorials & Tests](#tutorials--tests)
- [Authors](#-authors)
- [Acknowledgements](#acknowledgements)

## About

Chd.ElasticSearch is a full-text search library for .NET. It builds and searches a Lucene.NET index stored on local disk, with Turkish and English analyzers included. The package does not connect to an Elasticsearch server or cluster; Lucene.NET does the indexing and searching in-process, and the API hides the Lucene.NET setup (analyzers, writers, readers and field schema).

### Key Features

- Index and search any POCO class with zero config
- Full-text search; each word in the query is matched as a prefix (`query*`)
- Local/disk-persistent, no server or database required
- Small API: create an `Indexer`, write the index, search
- Targets .NET 8 (`net8.0`) and .NET 10 (`net10.0`); works in console, server, desktop and tool projects

## Installation

Install the package from NuGet:

```bash
dotnet add package Chd.ElasticSearch --version 10.1.4
```

The namespace is `Chd.Searching`, so add `using Chd.Searching;` to your code. Older versions used `Chd.Common.Searching`.

## Usage

### Basic Example

This console program writes two documents to an index and searches their content. Dictionary results from the expression overload contain every property of the class, plus `Score`, `Doc` and `ShardIndex`.

```csharp
using Chd.Searching;
using System;
using System.Collections.Generic;

namespace SearchDemo
{
    class MyDoc
    {
        public string Title { get; set; }
        public string Content { get; set; }
    }

    class Program
    {
        static void Main()
        {
            var indexer = new Indexer("C://Index");

            indexer.WriteIndex(new List<MyDoc>
            {
                new MyDoc { Title = "What is Lucene?", Content = "Lucene is a high-performance text search engine library." },
                new MyDoc { Title = "CHD Searching", Content = "Simple, .NET-native wrapper for Lucene search." }
            }, deleteAll: true);

            var results = indexer.Search<MyDoc>("lucene", x => x.Content);

            foreach (var r in results)
                Console.WriteLine($"{r["Title"]}: (score: {double.Parse(r["Score"]):0.00})");
        }
    }
}
```

Sample output:

```text
What is Lucene?: (score: 1.00)
CHD Searching: (score: 1.00)
```

### Custom Property Search

Pass field names as strings to search any property or several properties. This overload returns only the fields you name, together with `Score`, `Doc` and `ShardIndex`.

```csharp
using Chd.Searching;
using System.Collections.Generic;

public class SampleContainerClass
{
    public string S1 { get; set; }
    public string S2 { get; set; }
}

public class CustomSearchDemo
{
    public static void Run()
    {
        var indexer = new Indexer("C://Index");

        indexer.WriteIndex(new List<SampleContainerClass>
        {
            new SampleContainerClass { S1 = "dotnet full text", S2 = "test tag" },
            new SampleContainerClass { S1 = "another entry", S2 = "searchable data" }
        }, deleteAll: true);

        // Search on any property name(s)
        var results = indexer.Search("test", "S1", "S2");

        foreach (var dict in results)
            Console.WriteLine($"{dict["S1"]} | {dict["S2"]}"); // dotnet full text | test tag

        // Search one field and get all properties
        var byTag = indexer.Search<SampleContainerClass>("test", x => x.S2);
        Console.WriteLine(byTag[0]["S1"]); // dotnet full text
    }
}
```

### Typed Results

Pass field names to the generic `Search<T>()` overload to get objects back. `T` must have a parameterless constructor. Only writable properties are filled in.

```csharp
using Chd.Searching;

var productIndex = new Indexer("C://ProductIndex");
productIndex.WriteIndex(new List<IndexedProduct>
{
    new IndexedProduct { Id = 1, Name = "Mechanical keyboard", Stock = 12 }
}, deleteAll: true);

List<IndexedProduct> typed = productIndex.Search<IndexedProduct>("key", "Name");

// An empty array searches all properties
List<IndexedProduct> everywhere = productIndex.Search<IndexedProduct>("key", Array.Empty<string>());

public class IndexedProduct
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Stock { get; set; }
}
```

Values are converted to text with the invariant culture, and typed searches read them back with the same culture. Date and time values are stored in round-trip format. Typed searches convert strings, `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, enums, numeric types, `bool` and their nullable versions. If a value can't be converted, the property keeps its default value.

### Language Analyzers

The language passed to the constructor applies to both indexing and searching. This example uses Turkish rules:

```csharp
using Chd.Searching;

var pages = new List<Page>
{
    new Page { Text = "Işık seviyesi ayarlanabilir ve enerji tasarruflu lamba" }
};

var indexer = new Indexer("C://Index", SearchLanguage.Turkish);
indexer.WriteIndex(pages, deleteAll: true);

// "ışık", "Işık", and "IŞIK" find the same pages; "ve", "bir", "için" are not indexed.
var results = indexer.Search<Page>("ışık", x => x.Text);

public class Page
{
    public string Text { get; set; }
}
```

| Language | Lower-casing | Stop words |
|---|---|---|
| `SearchLanguage.Standard` | Language independent | None |
| `SearchLanguage.Turkish` | Turkish rules: `I` to `ı`, `İ` to `i` | 209 Turkish words |
| `SearchLanguage.English` | Invariant | 35 English words |

The language can also be passed per call: `indexer.WriteIndex(pages, true, SearchLanguage.Turkish)` and `indexer.Search<Page>("ışık", SearchLanguage.Turkish, x => x.Text)`.

Use the same language for writing and searching an index. Changing the language of an existing index requires rebuilding it with `deleteAll: true`.

## API Reference

### Indexer

`Chd.Searching.Indexer`

- `Indexer(string path)`: Set location for index disk storage. Uses `SearchLanguage.Standard`.
- `Indexer(string path, SearchLanguage language)`: Set location and the default language rules for indexing and searching.
- `SearchLanguage Language`: The default language of the indexer.
- `void WriteIndex<T>(List<T> objects, bool deleteAll)`: Indexes objects; set `deleteAll: true` to replace the index, `false` to append. Null objects in the list are skipped.
- `void WriteIndex<T>(List<T> objects, bool deleteAll, SearchLanguage language)`: Indexes objects with the given language rules.
- `List<Dictionary<string,string>> Search(string query, params string[] fields)`: Search by explicit field name(s). Each result contains only those fields plus `Score`, `Doc` and `ShardIndex`.
- `List<Dictionary<string,string>> Search<T>(string query, params Expression<Func<T,string>>[] selectors)`: Search by field selector(s). Each selector must point directly to a property. Each result is a dictionary with every property of `T` plus `Score`, `Doc` and `ShardIndex`.
- `List<T> Search<T>(string query, params string[] fields) where T : new()`: Search the given field names and get strongly-typed results. The relevance score is not copied to `T`.
- `Search(string query, SearchLanguage language, params string[] fields)`, `Search<T>(string query, SearchLanguage language, params Expression<Func<T,string>>[] selectors)` and `Search<T>(string query, SearchLanguage language, params string[] fields)`: Search with the language the index was written with.
- Every overload without a `SearchLanguage` parameter uses the default language of the indexer, so existing code keeps working unchanged.

To search all properties of `T` with typed results, pass `Array.Empty<string>()` as the fields argument. Calling `indexer.Search<T>("query")` without any field argument does not compile, because the compiler can't choose between the two `Search<T>()` overloads.

## Notes

- The NuGet package is Chd.ElasticSearch; the namespace is `Chd.Searching`.
- The index is persisted on disk. Replace it with `deleteAll: true` or append with `deleteAll: false`.
- Search results are ordered by Lucene relevance score. Dictionary searches return up to 1000 results; typed searches return up to 20.
- The query is treated as plain text, and Lucene query syntax characters are escaped. A word matches from its beginning, so `luc` finds "lucene", but `cene` does not.
- Works with any C# class whose public properties can be stored as text (POCO pattern). Each public property is stored as a separate field.
- Properties whose names start with `_` are stored unchanged, without analysis, under the name with underscores removed.
- The library also stores the class name in a field named `name`.
- Searching a folder that doesn't contain an index throws Lucene's `IndexNotFoundException`. Write the index first.

## Comparison to Lucene.NET

- Lucene.NET: Fast, flexible, but low-level and config-heavy.
- Chd.ElasticSearch:
  - Uses Lucene.NET internally, without the Lucene.NET setup code.
  - One NuGet package, one `using`, one call to index and one to search.
  - Analyzer, writer, reader and field schema handling is done by the library.
- If you want advanced custom analyzers or distributed clusters: use raw Lucene.NET.
- If you want code-first search in a .NET app without Lucene.NET setup: use this library.

## Tutorials & Tests

Working samples, unit tests, load tests and benchmarks for CHD packages are available in the public [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) repository. The [book search tutorial](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Search/Chd.Books.Api) indexes Turkish and English books and searches them with Chd.ElasticSearch.

## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

## Acknowledgements

- Built with Lucene.NET as its core search engine.
- Thanks to open source contributors and Lucene.NET maintainers.

> Feedback, feature requests and PRs welcome: [mehmet-yoldas/Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials)
