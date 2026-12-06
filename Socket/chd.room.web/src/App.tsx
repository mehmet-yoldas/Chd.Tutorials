import { FormEvent, useEffect, useRef, useState } from 'react'

const socketUrl = 'ws://localhost:6502/room'

type Line = {
  id: number
  text: string
}

export default function App() {
  const [announce, setAnnounce] = useState('The API can speak too.')
  const [error, setError] = useState('')

  async function broadcast(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const response = await fetch('/api/room/broadcast', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text: announce })
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    form.reset()
    setError('')
  }

  return (
    <main>
      <header>
        <h1>Room</h1>
        <p>
          HTTP asks once and the answer ends. A WebSocket stays open, so either side can speak next.
          Connect both people. A message is not painted on the screen by the sender: it comes back through <code>OnMessage</code> and <code>Sessions.Broadcast</code>, so both desks see it.
        </p>
      </header>
      <form onSubmit={broadcast}>
        <h2>Announce from the API</h2>
        <p className="hint">WebSocketClient.BroadcastMessage. No browser types this. Every open socket receives it.</p>
        <label>
          Text
          <input value={announce} onChange={event => setAnnounce(event.target.value)} required />
        </label>
        <button type="submit">BroadcastMessage</button>
      </form>
      {error ? <p className="error">{error}</p> : null}
      <div className="desks">
        <Desk name="Ada" />
        <Desk name="Can" />
      </div>
    </main>
  )
}

function Desk({ name }: { name: string }) {
  const socket = useRef<WebSocket | null>(null)
  const [person, setPerson] = useState(name)
  const [draft, setDraft] = useState('')
  const [open, setOpen] = useState(false)
  const [lines, setLines] = useState<Line[]>([])
  const nextId = useRef(1)

  function push(text: string) {
    const id = nextId.current++
    setLines(items => [{ id, text }, ...items].slice(0, 12))
  }

  function connect() {
    socket.current?.close()
    const next = new WebSocket(`${socketUrl}?token=${encodeURIComponent(person)}`)
    socket.current = next
    next.onopen = () => {
      setOpen(true)
      push('OnOpen. This socket stays open.')
    }
    next.onmessage = event => {
      const message = JSON.parse(String(event.data)) as { ClientId?: string; Data?: string }
      push(`OnMessage → Sessions.Broadcast. ${message.ClientId ?? '?'}: ${message.Data ?? ''}`)
    }
    next.onclose = () => {
      setOpen(false)
      push('OnClose. This socket is gone. The other person stays if their socket is still open.')
    }
  }

  function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!socket.current || socket.current.readyState !== WebSocket.OPEN) {
      push('Connect first. There is no open socket to send on.')
      return
    }
    socket.current.send(JSON.stringify({ ClientId: person, Data: draft }))
    setDraft('')
  }

  useEffect(() => () => socket.current?.close(), [])

  return (
    <section>
      <h2>{person}</h2>
      <p className="hint">{open ? 'Open' : 'Closed'} · {socketUrl}?token={encodeURIComponent(person)}</p>
      <label>
        Name
        <input value={person} onChange={event => setPerson(event.target.value)} disabled={open} />
      </label>
      <div className="row">
        <button type="button" onClick={connect} disabled={open}>Connect</button>
        <button type="button" onClick={() => socket.current?.close()} disabled={!open}>Close</button>
      </div>
      <form onSubmit={send}>
        <label>
          Say
          <input value={draft} onChange={event => setDraft(event.target.value)} />
        </label>
        <button type="submit">Send</button>
      </form>
      <ul>
        {lines.map(line => <li key={line.id}>{line.text}</li>)}
      </ul>
    </section>
  )
}
