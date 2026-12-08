import { FormEvent, useEffect, useState } from 'react'

type MediaItem = { name: string; kind: 'image' | 'video' | 'file'; place: 'minio' | 'disk' }
type GalleryView = { items: MediaItem[]; copies: MediaItem[]; disk: MediaItem[] }

const empty: GalleryView = { items: [], copies: [], disk: [] }

const destinations = [
  { id: 'image', label: 'Image pipeline', call: 'ImageUtils.SimpleUpload, or ImageUtils.Upload for several files' },
  { id: 'file', label: 'File as stored', call: 'FileUtils.Upload' },
  { id: 'disk-image', label: 'Image on the local folder', call: 'ImageUtils.UploadImageToFileServer' },
  { id: 'disk-file', label: 'File on the local folder', call: 'FileUtils.UploadToFileServer' },
]

const sizes = [
  { label: 'Original', query: '' },
  { label: '50%', query: 'percentage=50' },
  { label: '320×180', query: 'width=320&height=180' },
  { label: '16:9', query: 'aspect=16/9' },
  { label: 'Square', query: 'width=240&height=240&ignoreAspect=true' },
]

export default function App() {
  const [view, setView] = useState<GalleryView>(empty)
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  const [destination, setDestination] = useState('image')
  const [queries, setQueries] = useState<Record<string, string>>({})

  async function load() {
    try {
      const response = await fetch('/api/media', { cache: 'no-store' })
      if (!response.ok) {
        setMessage('The object store could not be loaded.')
        return
      }
      const body = await response.json()
      setMessage('')
      setView(Array.isArray(body) ? { items: body, copies: [], disk: [] } : body)
    } catch {
      setMessage('The object store could not be loaded.')
    }
  }

  useEffect(() => { void load() }, [])

  async function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    for (const key of [...form.keys()]) {
      const value = form.get(key)
      if (typeof value === 'string' && value.trim() === '')
        form.delete(key)
    }
    setBusy(true)
    setMessage('')
    try {
      const response = await fetch('/api/media', { method: 'POST', body: form })
      if (!response.ok) {
        setMessage(await response.text())
        return
      }
      const outcome = await response.json()
      const added = (outcome.items ?? []) as MediaItem[]
      if (outcome.errors?.length)
        setMessage(outcome.errors.join(' '))
      if (added.length > 0)
        setView(current => addStored(current, added))
      formElement.reset()
      setDestination('image')
      await load()
      if (added.length > 0)
        setView(current => addStored(current, added))
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Store failed.')
    } finally {
      setBusy(false)
    }
  }

  async function replace(name: string, file: File) {
    const body = new FormData()
    body.append('file', file)
    const response = await fetch('/api/media/' + encodePath(name), { method: 'PUT', body })
    if (!response.ok) {
      setMessage(await response.text())
      return
    }
    await load()
  }

  async function remove(item: MediaItem, permanent = false) {
    const without = (current: GalleryView) => ({
      items: current.items.filter(entry => entry.name !== item.name),
      copies: current.copies.filter(entry => entry.name !== item.name),
      disk: current.disk.filter(entry => entry.name !== item.name),
    })
    setView(without)
    const url = item.place === 'disk'
      ? '/api/disk/' + encodeURIComponent(item.name)
      : '/api/media/' + encodePath(item.name) + (permanent ? '?permanent=true' : '')
    const response = await fetch(url, { method: 'DELETE' })
    if (!response.ok) {
      setMessage(await response.text())
      await load()
      return
    }
    await load()
    if (permanent || item.place === 'disk')
      setView(without)
  }

  const call = destinations.find(item => item.id === destination)?.call
  const imageOptions = destination === 'image' || destination === 'disk-image'

  return (
    <main>
      <header>
        <div>
          <h1>Object storage</h1>
          <p>
            Chd.Min.IO on MinIO. Console <a href="http://localhost:9011">localhost:9011</a>,
            user minioadmin, password minioadmin, bucket gallery.
            API <a href="http://localhost:3348/api/media">localhost:3348</a>.
          </p>
        </div>
      </header>

      <form onSubmit={upload}>
        <h2>Store</h2>
        <label className="wide">
          Files
          <input name="files" type="file" multiple accept="image/*,video/*,.pdf,.txt" required />
        </label>
        <label>
          Where
          <select name="destination" value={destination} onChange={event => setDestination(event.target.value)}>
            {destinations.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
          </select>
        </label>
        <label>
          Prefix
          <input name="prefix" placeholder="batch" />
        </label>
        {imageOptions && <>
          <label>
            Format
            <select name="format" defaultValue="auto">
              <option value="auto">Auto</option>
              <option value="jpg">JPEG</option>
              <option value="png">PNG</option>
              <option value="webp">WebP</option>
            </select>
          </label>
          <label>Max KB<input name="maxKb" type="number" min={1} /></label>
          <label>Width<input name="width" type="number" min={1} /></label>
          <label>Height<input name="height" type="number" min={1} /></label>
          <label>Percent<input name="percentage" type="number" min={1} max={100} /></label>
          <label>Density<input name="density" type="number" min={1} /></label>
          <label>Depth<input name="depth" type="number" min={1} /></label>
          <label className="check">
            <input name="ignoreAspect" type="checkbox" value="true" />
            Ignore aspect ratio
          </label>
        </>}
        <button type="submit" disabled={busy}>{busy ? 'Storing…' : 'Store'}</button>
        <p className="call">{call}</p>
      </form>

      {message && <p className="message">{message}</p>}

      <section>
        <h2>MinIO</h2>
        {view.items.length === 0 && <p className="empty">Nothing stored in the bucket yet.</p>}
        <div className="grid">
          {view.items.map(item => (
            <Card
              key={item.name}
              item={item}
              query={queries[item.name] ?? ''}
              onQuery={query => setQueries(current => ({ ...current, [item.name]: query }))}
              onReplace={file => void replace(item.name, file)}
              onRemove={() => void remove(item)}
              onPurge={() => void remove(item, true)}
            />
          ))}
        </div>
      </section>

      <section>
        <h2>Previous copies</h2>
        <p>FileUtils.Update keeps the old object under updated/. FileUtils.Delete keeps it under deleted/. FileUtils.Remove deletes that copy for good.</p>
        {view.copies.length === 0 && <p className="empty">No previous copies yet.</p>}
        <div className="grid">
          {view.copies.map(item => <Card key={item.name} item={item} onPurge={() => void remove(item, true)} />)}
        </div>
      </section>

      <section>
        <h2>Local folder</h2>
        <p>ImageUtils.UploadImageToFileServer and FileUtils.UploadToFileServer write here, beside the API, in file-server.</p>
        {view.disk.length === 0 && <p className="empty">The local folder is empty.</p>}
        <div className="grid">
          {view.disk.map(item => <Card key={item.name} item={item} onPurge={() => void remove(item, true)} />)}
        </div>
      </section>
    </main>
  )
}

function Card({ item, query, onQuery, onReplace, onRemove, onPurge }: {
  item: MediaItem
  query?: string
  onQuery?: (query: string) => void
  onReplace?: (file: File) => void
  onRemove?: () => void
  onPurge?: () => void
}) {
  const src = item.place === 'disk'
    ? '/api/disk/' + encodeURIComponent(item.name)
    : '/api/media/' + encodePath(item.name) + (query ? '?' + query : '')
  return (
    <article>
      {item.kind === 'video' && <video src={src} controls />}
      {item.kind === 'image' && <img src={src} alt={item.name} />}
      {item.kind === 'file' && <a className="file" href={src}>{item.name.split('/').pop()}</a>}
      <footer>
        <span title={item.name}>{item.name.split('/').pop()}</span>
        {onRemove && <button type="button" onClick={onRemove}>Keep a copy</button>}
        {onPurge && <button type="button" onClick={onPurge}>Delete permanently</button>}
      </footer>
      {item.kind === 'image' && onQuery && (
        <div className="sizes">
          {sizes.map(size => (
            <button key={size.label} type="button" className={query === size.query ? 'on' : ''} onClick={() => onQuery(size.query)}>
              {size.label}
            </button>
          ))}
          <p>ImageUtils.Get. The first transformed read of a file is kept for 20 seconds.</p>
        </div>
      )}
      {onReplace && (
        <label className="replace">
          Replace
          <input type="file" onChange={event => {
            const file = event.target.files?.[0]
            event.target.value = ''
            if (file) onReplace(file)
          }} />
        </label>
      )}
    </article>
  )
}

function addStored(view: GalleryView, added: MediaItem[]): GalleryView {
  const items = [...view.items]
  const disk = [...view.disk]
  for (const item of added) {
    const list = item.place === 'disk' ? disk : items
    if (!list.some(existing => existing.name === item.name))
      list.push(item)
  }
  const byName = (left: MediaItem, right: MediaItem) => left.name.localeCompare(right.name)
  return { items: items.sort(byName), copies: view.copies, disk: disk.sort(byName) }
}

function encodePath(name: string) {
  return name.split('/').map(encodeURIComponent).join('/')
}
