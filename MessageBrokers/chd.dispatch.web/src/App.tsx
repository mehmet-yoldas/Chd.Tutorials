import { FormEvent, useEffect, useState } from 'react'

type Received = {
  bus: string
  call: string
  text: string
  at: string
}

export default function App() {
  const [notes, setNotes] = useState<Received[]>([])
  const [error, setError] = useState('')

  async function load() {
    const response = await fetch('/api/dispatch', { cache: 'no-store' })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setNotes(await response.json())
    setError('')
  }

  useEffect(() => {
    void load()
    const timer = window.setInterval(() => void load(), 1000)
    return () => window.clearInterval(timer)
  }, [])

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)
    const response = await fetch('/api/dispatch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        text: data.get('text'),
        call: data.get('call')
      })
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    form.reset()
    setError('')
    await load()
  }

  return (
    <main>
      <header>
        <h1>MessageBrokers</h1>
        <p>Chd.Kafka and Chd.MQ. Kafka is localhost:3343. RabbitMQ is localhost:3344, user rabbitadmin, password rabbitadmin.</p>
      </header>
      <form onSubmit={send}>
        <h2>Send</h2>
        <label>
          Note
          <input name="text" required />
        </label>
        <label>
          Call
          <select name="call" defaultValue="kafka">
            <option value="kafka">Kafka · IKafkaProducer.PublishAsync</option>
            <option value="rabbit">RabbitMQ · IMQProducer.PublishAsync</option>
            <option value="mqutils">RabbitMQ · MQUtils.PublishAsync</option>
          </select>
        </label>
        <button type="submit">Send</button>
      </form>
      {error ? <p className="error">{error}</p> : null}
      <div className="lanes">
        <Lane title="Kafka" notes={notes.filter(note => note.bus === 'Kafka')} />
        <Lane title="RabbitMQ" notes={notes.filter(note => note.bus === 'RabbitMQ')} />
      </div>
    </main>
  )
}

function Lane({ title, notes }: { title: string; notes: Received[] }) {
  return (
    <section className={title === 'Kafka' ? 'kafka' : 'rabbit'}>
      <h2>{title}</h2>
      {notes.length === 0 ? <p>Nothing received here yet.</p> : null}
      <div className="cards">
        {notes.map(note => (
          <article key={`${note.at}-${note.call}-${note.text}`}>
            <p className="bus">{note.bus}</p>
            <p className="via">{note.call}</p>
            <p className="text">{note.text}</p>
          </article>
        ))}
      </div>
    </section>
  )
}
