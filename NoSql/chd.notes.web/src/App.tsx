import { FormEvent, useEffect, useState } from 'react'

type Note = {
  id: string
  title: string
  body: string
  via: string
}

export default function App() {
  const [notes, setNotes] = useState<Note[]>([])
  const [error, setError] = useState('')

  async function load() {
    const response = await fetch('/api/notes', { cache: 'no-store' })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setNotes(await response.json())
    setError('')
  }

  useEffect(() => {
    void load()
  }, [])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)
    const response = await fetch('/api/notes', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        title: data.get('title'),
        body: data.get('body'),
        via: data.get('via')
      })
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    const note = (await response.json()) as Note
    setNotes(items => [note, ...items.filter(item => item.id !== note.id)])
    form.reset()
    const listed = await fetch('/api/notes', { cache: 'no-store' })
    if (!listed.ok) {
      setError(await listed.text())
      return
    }
    const items = (await listed.json()) as Note[]
    setNotes(items.some(item => item.id === note.id) ? items : [note, ...items])
    setError('')
  }

  async function replace(note: Note, title: string, body: string) {
    const via = note.via.includes('notes') ? 'named' : 'class'
    const response = await fetch(`/api/notes/${note.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title, body, via })
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    const saved = (await response.json()) as Note
    setNotes(items => items.map(item => (item.id === saved.id ? saved : item)))
    setError('')
  }

  async function remove(note: Note) {
    setNotes(items => items.filter(item => item.id !== note.id))
    const via = note.via.includes('notes') ? 'named' : 'class'
    const response = await fetch(`/api/notes/${note.id}?via=${via}`, { method: 'DELETE' })
    if (!response.ok && response.status !== 204) {
      setError(await response.text())
      await load()
      return
    }
    await load()
    setNotes(items => items.filter(item => item.id !== note.id))
    setError('')
  }

  return (
    <main>
      <header>
        <h1>Notes</h1>
        <p>Chd.Mongo.Client. AddMongoDB reads the MongoDB section. Save, replace, and delete go through ConnectionManager.GetTable.</p>
      </header>
      <form onSubmit={save}>
        <h2>Save</h2>
        <label>
          Title
          <input name="title" required />
        </label>
        <label>
          Text
          <input name="body" />
        </label>
        <label>
          Call
          <select name="via" defaultValue="class">
            <option value="class">GetTable&lt;Note&gt;().InsertOne</option>
            <option value="named">GetTable&lt;Note&gt;("notes").InsertOne</option>
          </select>
        </label>
        <button type="submit">Save</button>
      </form>
      {error ? <p className="error">{error}</p> : null}
      <section>
        <h2>Saved</h2>
        {notes.length === 0 ? <p>No notes yet.</p> : null}
        <div className="cards">
          {notes.map(note => (
            <NoteCard key={note.id} note={note} onReplace={replace} onDelete={remove} />
          ))}
        </div>
      </section>
    </main>
  )
}

function NoteCard({
  note,
  onReplace,
  onDelete
}: {
  note: Note
  onReplace: (note: Note, title: string, body: string) => Promise<void>
  onDelete: (note: Note) => Promise<void>
}) {
  const [title, setTitle] = useState(note.title)
  const [body, setBody] = useState(note.body)

  return (
    <article>
      <p className="via">{note.via}</p>
      <input value={title} onChange={event => setTitle(event.target.value)} />
      <input value={body} onChange={event => setBody(event.target.value)} />
      <div>
        <button type="button" onClick={() => void onReplace(note, title, body)}>ReplaceOne</button>
        <button type="button" onClick={() => void onDelete(note)}>DeleteOne</button>
      </div>
    </article>
  )
}
