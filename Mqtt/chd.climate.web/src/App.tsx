import { FormEvent, useEffect, useState } from 'react'

type Reading = {
  temperature: number
  humidity: number
  sentAt: string
  receivedAt: string
  payload: string
}

type Snapshot = {
  intervalSeconds: number
  topic: string
  broker: string
  received: number
  lastError: string | null
  latest: Reading | null
  recent: Reading[]
}

export default function App() {
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null)
  const [seconds, setSeconds] = useState('5')
  const [error, setError] = useState('')
  const [fresh, setFresh] = useState(false)

  const receivedAt = snapshot?.latest?.receivedAt

  useEffect(() => {
    let active = true
    async function load() {
      try {
        const response = await fetch('/api/climate', { cache: 'no-store' })
        if (!response.ok) {
          if (active)
            setError(await response.text())
          return
        }
        const next = (await response.json()) as Snapshot
        if (!active)
          return
        setSnapshot(next)
        setError('')
      } catch {
        if (active)
          setError('The sensor API is not reachable.')
      }
    }
    void load()
    const timer = setInterval(() => void load(), 500)
    return () => {
      active = false
      clearInterval(timer)
    }
  }, [])

  useEffect(() => {
    if (!receivedAt)
      return
    setFresh(true)
    const timer = setTimeout(() => setFresh(false), 600)
    return () => clearTimeout(timer)
  }, [receivedAt])

  async function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const value = Number(seconds)
    const response = await fetch('/api/climate/interval', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ seconds: value }),
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setSnapshot(await response.json())
    setError('')
  }

  const latest = snapshot?.latest

  return (
    <main>
      <header>
        <h1>Climate sensor</h1>
        <p>
          Chd.MQTT. A room sensor publishes temperature and humidity to a broker running inside the API.
          The picture and the text below it both come from the message that arrived.
        </p>
      </header>

      <form onSubmit={apply}>
        <label htmlFor="seconds">Send every</label>
        <input
          id="seconds"
          type="number"
          min={1}
          max={60}
          value={seconds}
          onChange={event => setSeconds(event.target.value)}
        />
        <span>seconds</span>
        <button type="submit">Apply</button>
        <em>{snapshot ? `now ${snapshot.intervalSeconds}s · ${snapshot.broker} · ${snapshot.topic}` : 'connecting'}</em>
      </form>

      {error ? <p className="error">{error}</p> : null}
      {snapshot?.lastError ? <p className="error">{snapshot.lastError}</p> : null}

      <section className={`device ${fresh ? 'fresh' : ''}`}>
        <div className="gauges">
          <Thermometer value={latest?.temperature ?? null} />
          <Humidity value={latest?.humidity ?? null} />
        </div>
        <p className="reading">
          {latest
            ? <>Measured temperature: <strong>{latest.temperature} °C</strong> · Humidity: <strong>{latest.humidity}%</strong></>
            : 'Waiting for the first reading.'}
        </p>
        <p className="meta">
          {latest
            ? `Received ${new Date(latest.receivedAt).toLocaleTimeString()} · ${snapshot?.received ?? 0} readings so far`
            : 'Temperature is 30 minus a random 0–5. Humidity is 50 minus a random 0–5.'}
        </p>
      </section>

      <section className="incoming">
        <h2>Incoming message</h2>
        <pre>{latest?.payload ?? '—'}</pre>
      </section>

      {snapshot && snapshot.recent.length > 0 ? (
        <section className="recent">
          <h2>Recent readings</h2>
          <ul>
            {snapshot.recent.map(reading => (
              <li key={reading.receivedAt}>
                <time>{new Date(reading.receivedAt).toLocaleTimeString()}</time>
                <span>{reading.temperature} °C</span>
                <span>{reading.humidity}%</span>
              </li>
            ))}
          </ul>
        </section>
      ) : null}
    </main>
  )
}

function Thermometer({ value }: { value: number | null }) {
  const level = value === null ? 0 : clamp((value - 24) / 7)
  const height = 148 * level
  return (
    <figure>
      <svg viewBox="0 0 160 300" role="img" aria-label={value === null ? 'Temperature' : `${value} degrees Celsius`}>
        <rect x="68" y="28" width="24" height="176" rx="12" fill="#e7e5e4" />
        <rect x="73" y={198 - height} width="14" height={height + 8} rx="7" fill="#dc2626" />
        <circle cx="80" cy="214" r="32" fill={value === null ? '#a8a29e' : '#dc2626'} />
        <text x="80" y="210" textAnchor="middle" fill="#fff" fontSize="18" fontWeight="700">
          {value === null ? '—' : value}
        </text>
        <text x="80" y="228" textAnchor="middle" fill="#fee2e2" fontSize="11">°C</text>
        {[25, 28, 30].map(mark => {
          const y = 198 - 148 * clamp((mark - 24) / 7)
          return (
            <g key={mark}>
              <line x1="96" y1={y} x2="108" y2={y} stroke="#a8a29e" strokeWidth="2" />
              <text x="114" y={y + 4} fill="#57534e" fontSize="11">{mark}</text>
            </g>
          )
        })}
      </svg>
      <figcaption>Temperature</figcaption>
    </figure>
  )
}

function Humidity({ value }: { value: number | null }) {
  const level = value === null ? 0 : clamp((value - 44) / 7)
  const height = 150 * level
  return (
    <figure>
      <svg viewBox="0 0 160 300" role="img" aria-label={value === null ? 'Humidity' : `${value} percent humidity`}>
        <defs>
          <clipPath id="drop">
            <path d="M80 36 C80 36 38 112 38 168 a42 42 0 0 0 84 0 C122 112 80 36 80 36 Z" />
          </clipPath>
        </defs>
        <path d="M80 36 C80 36 38 112 38 168 a42 42 0 0 0 84 0 C122 112 80 36 80 36 Z" fill="#e7e5e4" />
        <rect x="30" y={210 - height} width="100" height={height + 20} fill="#0284c7" clipPath="url(#drop)" />
        <rect x="48" y="156" width="64" height="30" rx="8" fill="#0c4a6e" />
        <text x="80" y="177" textAnchor="middle" fill="#fff" fontSize="18" fontWeight="700">
          {value === null ? '—' : `${value}%`}
        </text>
      </svg>
      <figcaption>Humidity</figcaption>
    </figure>
  )
}

function clamp(value: number) {
  return Math.min(1, Math.max(0, value))
}
