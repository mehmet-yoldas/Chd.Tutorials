import { FormEvent, ReactNode, useEffect, useState } from 'react'

type Language = 'Turkish' | 'English'

type Book = {
  id: string
  name: string
  description: string
  url: string
  language: Language
  status: 'idle' | 'downloading' | 'indexing' | 'ready' | 'failed'
  percent: number | null
  detail: string
  pages: number
}

type Hit = {
  book: string
  bookName: string
  page: number
  score: number
  snippet: string
}

type Hadith = {
  number: string
  text: string
}

type Page = {
  book: string
  bookName: string
  page: number
  pageCount: number
  hadiths: Hadith[]
}

const statusLabel: Record<Book['status'], string> = {
  idle: 'Not downloaded',
  downloading: 'Downloading',
  indexing: 'Indexing',
  ready: 'Indexed',
  failed: 'Failed'
}

const languages: Language[] = ['English', 'Turkish']

const example: Record<Language, string> = {
  Turkish: 'namaz',
  English: 'prayer'
}

export default function App() {
  const [books, setBooks] = useState<Book[]>([])
  const [tab, setTab] = useState<Language>('English')
  const [language, setLanguage] = useState<Language>('English')
  const [query, setQuery] = useState('')
  const [searched, setSearched] = useState('')
  const [hits, setHits] = useState<Hit[]>([])
  const [total, setTotal] = useState<number | null>(null)
  const [page, setPage] = useState<Page | null>(null)
  const [error, setError] = useState('')

  const busy = books.some(book => book.status === 'downloading' || book.status === 'indexing')
  const anyReady = books.some(book => book.language === language && book.status === 'ready')

  async function loadBooks() {
    const response = await fetch('/api/books', { cache: 'no-store' })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setBooks(await response.json())
  }

  useEffect(() => {
    void loadBooks()
  }, [])

  useEffect(() => {
    if (!busy)
      return
    const timer = setInterval(() => void loadBooks(), 500)
    return () => clearInterval(timer)
  }, [busy])

  useEffect(() => {
    document.querySelector('.reader mark')?.scrollIntoView({ block: 'center', behavior: 'smooth' })
  }, [page])

  async function index(book: Book) {
    setError('')
    const response = await fetch(`/api/books/${book.id}/index`, { method: 'POST' })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    await loadBooks()
  }

  async function search(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const text = query.trim()
    if (!text)
      return
    const response = await fetch(`/api/search?q=${encodeURIComponent(text)}&language=${language}`)
    if (!response.ok) {
      setError(await response.text())
      return
    }
    const result = (await response.json()) as { total: number; hits: Hit[] }
    setSearched(text)
    setHits(result.hits)
    setTotal(result.total)
    setError('')
    if (result.hits.length > 0)
      await open(result.hits[0].book, result.hits[0].page)
    else
      setPage(null)
  }

  async function open(book: string, number: number) {
    const response = await fetch(`/api/books/${book}/pages/${number}`)
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setPage(await response.json())
    setError('')
  }

  const hitIndex = page ? hits.findIndex(hit => hit.book === page.book && hit.page === page.page) : -1
  const shown = books.filter(book => book.language === tab)
  const indexed = shown.filter(book => book.status === 'ready').length

  function selectTab(value: Language) {
    setTab(value)
    setLanguage(value)
  }

  return (
    <main>
      <header>
        <h1>Book search</h1>
        <p>Chd.ElasticSearch. Each book is downloaded, split into pages of 10 hadiths, and written to a Lucene index on disk. No search server is running.</p>
      </header>

      <div className="layout">
        <aside className="books">
          <div className="tabs" role="tablist">
            {languages.map(value => (
              <button
                type="button"
                role="tab"
                key={value}
                aria-selected={tab === value}
                className={tab === value ? 'tab active' : 'tab'}
                onClick={() => selectTab(value)}
              >
                {value} <span>{books.filter(book => book.language === value).length}</span>
              </button>
            ))}
          </div>
          <p className="legend">
            {indexed} of {shown.length} indexed · <span className="dot ready" /> indexed · <span className="dot" /> to index
          </p>
          {shown.map(book => (
            <article key={book.id} className={`book ${book.status}`}>
              <h2>{book.name}</h2>
              <p>{book.description}</p>
              <div className="progress">
                <div className="bar" style={{ width: `${book.percent ?? (book.status === 'downloading' ? 100 : 0)}%` }} />
              </div>
              <p className="status">
                <strong>
                  {statusLabel[book.status]}
                  {book.percent !== null && (book.status === 'downloading' || book.status === 'indexing') ? ` ${book.percent}%` : ''}
                </strong>
                {' · '}
                {book.detail}
              </p>
              <button
                type="button"
                disabled={book.status === 'downloading' || book.status === 'indexing'}
                onClick={() => void index(book)}
              >
                {book.status === 'ready' ? 'Download and index again' : 'Download and index'}
              </button>
            </article>
          ))}
        </aside>

        <div className="content">
          <form onSubmit={search}>
            <select
              value={language}
              onChange={event => setLanguage(event.target.value as Language)}
              aria-label="Search language"
              title="The analyzer of this language reads the search text"
            >
              {languages.map(value => (
                <option key={value} value={value}>{value}</option>
              ))}
            </select>
            <input
              value={query}
              onChange={event => setQuery(event.target.value)}
              placeholder={anyReady ? `Search the ${language} books, for example: ${example[language]}` : `Index a ${language} book first`}
            />
            <button type="submit" disabled={!anyReady || !query.trim()}>Search</button>
          </form>

          {error ? <p className="error">{error}</p> : null}

          {total !== null ? (
            <section className="results">
              <div className="hits">
                <h2>{total === 0 ? 'No page found' : `${total.toLocaleString()} pages found`}</h2>
                {total > hits.length ? <p>Showing the best {hits.length}.</p> : null}
                {hits.map(hit => (
                  <button
                    type="button"
                    key={`${hit.book}-${hit.page}`}
                    className={page?.book === hit.book && page.page === hit.page ? 'hit active' : 'hit'}
                    onClick={() => void open(hit.book, hit.page)}
                  >
                    <strong>{hit.bookName} · page {hit.page}</strong>
                    <span>{highlight(hit.snippet, searched)}</span>
                  </button>
                ))}
              </div>

              {page ? (
                <article className="reader">
                  <p className="source">
                    Source: <strong>{page.bookName}</strong>, page {page.page} of {page.pageCount}
                    {hitIndex >= 0 ? ` · result ${hitIndex + 1} of ${hits.length}` : ''}
                  </p>
                  <nav>
                    <button type="button" disabled={page.page <= 1} onClick={() => void open(page.book, page.page - 1)}>
                      Previous page
                    </button>
                    <button type="button" disabled={page.page >= page.pageCount} onClick={() => void open(page.book, page.page + 1)}>
                      Next page
                    </button>
                    <button
                      type="button"
                      disabled={hitIndex <= 0}
                      onClick={() => void open(hits[hitIndex - 1].book, hits[hitIndex - 1].page)}
                    >
                      Previous result
                    </button>
                    <button
                      type="button"
                      disabled={hitIndex < 0 || hitIndex >= hits.length - 1}
                      onClick={() => void open(hits[hitIndex + 1].book, hits[hitIndex + 1].page)}
                    >
                      Next result
                    </button>
                  </nav>
                  {page.hadiths.map((hadith, index) => (
                    <div key={index} className="hadith">
                      <span className="number">{hadith.number}</span>
                      <p>{highlight(hadith.text, searched)}</p>
                    </div>
                  ))}
                </article>
              ) : null}
            </section>
          ) : null}
        </div>
      </div>
    </main>
  )
}

function highlight(text: string, query: string): ReactNode {
  const words = query.split(/\s+/).filter(Boolean).map(word => word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'))
  if (words.length === 0)
    return text
  const pattern = new RegExp(`(${words.join('|')})`, 'giu')
  return text.split(pattern).map((part, index) => (index % 2 === 1 ? <mark key={index}>{part}</mark> : part))
}
