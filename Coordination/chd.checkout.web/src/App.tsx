import { useEffect, useState } from 'react'

type StatusResponse = {
  redis: string
  stock: number
  soldCount: number
  totalChargesExecuted: number
}

type LockResult = {
  buyer: string
  acquiredLock: boolean
  sold: boolean
  remainingStock: number
  soldCount: number
  reason: string
  elapsedMs: number
}

type PaymentReceipt = {
  receiptId: string
  key: string
  amount: number
  chargeNumber: number
  chargedAtUtc: string
}

type IdempotencyResult = {
  requestNo: number
  key: string
  executed: boolean
  duplicate: boolean
  receipt: PaymentReceipt
  totalChargesExecuted: number
  elapsedMs: number
}

type SagaEvent = {
  step: string
  kind: 'action' | 'compensation' | 'error'
  status: 'ok' | 'failed'
  detail: string
  atMs: number
}

type SagaResult = {
  sagaId: string
  succeeded: boolean
  failStep: string
  error: string | null
  events: SagaEvent[]
  finalState: {
    stockReserved: boolean
    paymentCharged: boolean
    shipmentCreated: boolean
  }
}

function randomKey() {
  return `pay-${Math.random().toString(36).slice(2, 8)}`
}

export default function App() {
  const [status, setStatus] = useState<StatusResponse | null>(null)
  const [error, setError] = useState('')

  // Lock section
  const [resetStock, setResetStock] = useState(1)
  const [buyersCount, setBuyersCount] = useState(5)
  const [lockBusy, setLockBusy] = useState(false)
  const [lockResults, setLockResults] = useState<LockResult[]>([])

  // Idempotency section
  const [idemKey, setIdemKey] = useState(randomKey)
  const [amount, setAmount] = useState('149.90')
  const [idemCount, setIdemCount] = useState(4)
  const [idemBusy, setIdemBusy] = useState(false)
  const [idemResults, setIdemResults] = useState<IdempotencyResult[]>([])

  // Saga section
  const [failStep, setFailStep] = useState('create-shipment')
  const [sagaBusy, setSagaBusy] = useState(false)
  const [sagaResult, setSagaResult] = useState<SagaResult | null>(null)

  async function refreshStatus() {
    const response = await fetch('/api/checkout')
    if (response.ok) {
      setStatus(await response.json())
    }
  }

  useEffect(() => {
    refreshStatus().catch(() => {})
  }, [])

  async function handleResetStock() {
    setError('')
    const response = await fetch('/api/checkout/lock/reset', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ stock: resetStock })
    })
    if (!response.ok) {
      setError(await response.text())
      return
    }
    setLockResults([])
    await refreshStatus()
  }

  async function handleConcurrentBuy() {
    setError('')
    setLockBusy(true)
    try {
      const count = Math.max(1, Math.min(20, buyersCount))
      const requests = Array.from({ length: count }, (_, index) =>
        fetch('/api/checkout/lock/purchase', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ buyer: `Buyer #${index + 1}` })
        }).then(async r => {
          if (!r.ok) throw new Error(await r.text())
          return (await r.json()) as LockResult
        })
      )
      const results = await Promise.all(requests)
      setLockResults(results)
      await refreshStatus()
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e))
    } finally {
      setLockBusy(false)
    }
  }

  async function sendIdempotentBatch(count: number) {
    setError('')
    setIdemBusy(true)
    try {
      const parsedAmount = Number(amount) || 149.9
      const requests = Array.from({ length: count }, (_, index) =>
        fetch('/api/checkout/idempotency/charge', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ key: idemKey, amount: parsedAmount })
        }).then(async r => {
          if (!r.ok) throw new Error(await r.text())
          const data = await r.json()
          return { ...data, requestNo: index + 1 } as IdempotencyResult
        })
      )
      const results = await Promise.all(requests)
      setIdemResults(results)
      await refreshStatus()
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e))
    } finally {
      setIdemBusy(false)
    }
  }

  async function handleRunSaga() {
    setError('')
    setSagaBusy(true)
    try {
      const response = await fetch('/api/checkout/saga/order', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ failStep })
      })
      if (!response.ok) {
        setError(await response.text())
        return
      }
      setSagaResult(await response.json())
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e))
    } finally {
      setSagaBusy(false)
    }
  }

  return (
    <main>
      <header>
        <h1>Distributed Coordination</h1>
        <p>
          Three Redis-backed primitives from <code>Chd.Coordination</code>: distributed lock, idempotency, and saga with compensation.
          {status ? <> Connected to <code>{status.redis}</code>.</> : null}
        </p>
      </header>

      {error ? <p className="error">{error}</p> : null}

      <section>
        <h2>1. Distributed Lock</h2>
        <p className="hint">
          <code>_coordinator.Lock.RunAsync</code> serializes concurrent buyers on the same stock key so stock never goes negative.
        </p>
        <div className="summary">
          <span>Stock remaining: <strong>{status?.stock ?? '-'}</strong></span>
          <span>Sold: <strong>{status?.soldCount ?? '-'}</strong></span>
        </div>
        <div className="controls">
          <label>
            Initial stock
            <input
              type="number"
              min={0}
              max={20}
              value={resetStock}
              onChange={e => setResetStock(Number(e.target.value))}
            />
          </label>
          <button type="button" className="secondary" onClick={handleResetStock} disabled={lockBusy}>
            Reset stock
          </button>
          <label>
            Concurrent requests
            <input
              type="number"
              min={1}
              max={20}
              value={buyersCount}
              onChange={e => setBuyersCount(Number(e.target.value))}
            />
          </label>
          <button type="button" onClick={handleConcurrentBuy} disabled={lockBusy}>
            {lockBusy ? 'Running...' : `Fire ${buyersCount} concurrent buys`}
          </button>
        </div>
        {lockResults.length > 0 ? (
          <table>
            <thead>
              <tr>
                <th>Buyer</th>
                <th>Outcome</th>
                <th>Remaining stock</th>
                <th>Elapsed</th>
              </tr>
            </thead>
            <tbody>
              {lockResults.map(r => (
                <tr key={r.buyer}>
                  <td>{r.buyer}</td>
                  <td>
                    <span className={`badge ${r.sold ? 'ok' : 'skip'}`}>
                      {r.sold ? 'Purchased' : 'Out of stock'}
                    </span>
                  </td>
                  <td>{r.remainingStock}</td>
                  <td>{r.elapsedMs} ms</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}
      </section>

      <section>
        <h2>2. Idempotency</h2>
        <p className="hint">
          <code>_coordinator.Idempotency.RunAsync</code> runs the payment body once for a key; concurrent or repeated calls with the same key skip execution and receive the same receipt.
        </p>
        <div className="summary">
          <span>Total charges executed on server: <strong>{status?.totalChargesExecuted ?? '-'}</strong></span>
        </div>
        <div className="controls">
          <label>
            Idempotency key
            <input value={idemKey} onChange={e => setIdemKey(e.target.value)} />
          </label>
          <button
            type="button"
            className="secondary"
            onClick={() => {
              setIdemKey(randomKey())
              setIdemResults([])
            }}
            disabled={idemBusy}
          >
            New key
          </button>
          <label>
            Amount
            <input value={amount} onChange={e => setAmount(e.target.value)} />
          </label>
          <label>
            Concurrent requests
            <input
              type="number"
              min={1}
              max={10}
              value={idemCount}
              onChange={e => setIdemCount(Number(e.target.value))}
            />
          </label>
          <button type="button" onClick={() => sendIdempotentBatch(Math.max(1, Math.min(10, idemCount)))} disabled={idemBusy}>
            {idemBusy ? 'Sending...' : `Send ${idemCount} with same key`}
          </button>
          <button type="button" className="secondary" onClick={() => sendIdempotentBatch(1)} disabled={idemBusy}>
            Retry once
          </button>
        </div>
        {idemResults.length > 0 ? (
          <table>
            <thead>
              <tr>
                <th>Request</th>
                <th>Result</th>
                <th>Receipt ID</th>
                <th>Charge #</th>
                <th>Elapsed</th>
              </tr>
            </thead>
            <tbody>
              {idemResults.map(r => (
                <tr key={r.requestNo}>
                  <td>#{r.requestNo}</td>
                  <td>
                    <span className={`badge ${r.executed ? 'ok' : 'skip'}`}>
                      {r.executed ? 'Executed' : 'Duplicate (skipped)'}
                    </span>
                  </td>
                  <td><code>{r.receipt.receiptId}</code></td>
                  <td>{r.receipt.chargeNumber}</td>
                  <td>{r.elapsedMs} ms</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}
      </section>

      <section>
        <h2>3. Saga with Compensation</h2>
        <p className="hint">
          <code>_coordinator.Saga.RunAsync</code> runs <code>reserve-stock</code>, <code>charge-payment</code>, and <code>create-shipment</code>. Each completed step registers a compensation via <code>saga.Step(name, action, compensate)</code> and rolls back in reverse order on failure.
        </p>
        <div className="controls">
          <label>
            Fail at step
            <select value={failStep} onChange={e => setFailStep(e.target.value)}>
              <option value="none">None (all steps succeed)</option>
              <option value="reserve-stock">reserve-stock</option>
              <option value="charge-payment">charge-payment</option>
              <option value="create-shipment">create-shipment</option>
            </select>
          </label>
          <button type="button" onClick={handleRunSaga} disabled={sagaBusy}>
            {sagaBusy ? 'Running saga...' : 'Run order saga'}
          </button>
        </div>
        {sagaResult ? (
          <>
            <div className="summary">
              <span>Saga ID: <code>{sagaResult.sagaId}</code></span>
              <span>
                Status:{' '}
                <span className={`badge ${sagaResult.succeeded ? 'ok' : 'err'}`}>
                  {sagaResult.succeeded ? 'Completed' : 'Failed & Compensated'}
                </span>
              </span>
              <span>Stock reserved: <strong>{String(sagaResult.finalState.stockReserved)}</strong></span>
              <span>Payment charged: <strong>{String(sagaResult.finalState.paymentCharged)}</strong></span>
              <span>Shipment created: <strong>{String(sagaResult.finalState.shipmentCreated)}</strong></span>
            </div>
            {sagaResult.error ? <p className="error">Error: {sagaResult.error}</p> : null}
            <table>
              <thead>
                <tr>
                  <th>#</th>
                  <th>Step</th>
                  <th>Phase</th>
                  <th>Detail</th>
                  <th>At</th>
                </tr>
              </thead>
              <tbody>
                {sagaResult.events.map((ev, index) => (
                  <tr key={index}>
                    <td>{index + 1}</td>
                    <td><code>{ev.step}</code></td>
                    <td>
                      <span
                        className={`badge ${
                          ev.kind === 'compensation' ? 'comp' : ev.kind === 'error' ? 'err' : 'ok'
                        }`}
                      >
                        {ev.kind}
                      </span>
                    </td>
                    <td>{ev.detail}</td>
                    <td>{ev.atMs} ms</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </>
        ) : null}
      </section>
    </main>
  )
}
