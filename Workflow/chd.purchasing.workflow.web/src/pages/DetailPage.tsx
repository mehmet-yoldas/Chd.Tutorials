import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { purchasingApi } from '../api'
import { useRole } from '../role'
import { FlowNode, RequestDetail } from '../types'

const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
export function DetailPage() {
  const { id } = useParams()
  const requestId = Number(id)
  const { role } = useRole()
  const [detail, setDetail] = useState<RequestDetail>()
  const [note, setNote] = useState('')
  const [error, setError] = useState('')

  function load() {
    return purchasingApi.detail(requestId).then(setDetail)
  }

  useEffect(() => {
    load().catch(() => setError('That request did not load.'))
  }, [requestId, role])

  async function act(run: () => Promise<unknown>) {
    setError('')
    try {
      await run()
      setNote('')
      await load()
    } catch {
      setError('That action could not run.')
    }
  }

  if (!detail) return <p className="message">{error || 'Loading...'}</p>

  const request = detail.request

  return (
    <section>
      <p><Link to="/">Requests</Link> · <Link to="/inbox">Inbox</Link></p>
      <h2>{request.title}</h2>
      <p>{request.description}</p>
      <p>{money.format(request.amount)} · {request.department} · {request.category}</p>
      <p>
        {request.isUrgent ? 'Urgent. ' : ''}
        {request.isInternational ? 'International. ' : ''}
        {request.isRevision ? `Revision ${request.revisionCount}.` : ''}
      </p>
      {detail.flow && (
        <>
          <h3>Workflow</h3>
          <FlowTree node={detail.flow} />
        </>
      )}
      {(request.status === 'Rejected' || request.status === 'RevisionRequested') && (
        <p className={`status ${request.status}`}>{request.status}</p>
      )}
      {request.actions.length > 0 && (
        <form onSubmit={event => event.preventDefault()}>
          <input value={note} placeholder="Note" onChange={event => setNote(event.target.value)} />
          {request.actions.includes('submit') && <button type="button" onClick={() => act(() => purchasingApi.submit(request.id))}>Submit</button>}
          {request.actions.includes('approve') && <button type="button" onClick={() => act(() => purchasingApi.approve(request.id, note))}>Approve</button>}
          {request.actions.includes('reject') && <button type="button" className="danger" onClick={() => act(() => purchasingApi.reject(request.id, note))}>Reject</button>}
          {request.actions.includes('revise') && <button type="button" onClick={() => act(() => purchasingApi.revise(request.id, note))}>Send back</button>}
          {request.actions.includes('edit') && <Link to={`/requests/${request.id}/edit`}>Edit</Link>}
        </form>
      )}
      <h3>History</h3>
      <ol className="history">
        {detail.history.map(entry => (
          <li key={entry.id}>
            <strong>{entry.actorName}</strong> · {entry.actorRole} · {entry.action}
            <div>{entry.fromStatus} → {entry.toStatus}</div>
            <div>{entry.note}</div>
          </li>
        ))}
      </ol>
      <p className="message">{error}</p>
    </section>
  )
}

function FlowTree({ node }: { node: FlowNode }) {
  const mark = node.current ? 'current' : node.visited ? 'done' : ''
  return (
    <ul className="tree">
      <li className={mark}>
        {node.title}
        {node.next.map(child => <FlowTree key={child.id} node={child} />)}
      </li>
    </ul>
  )
}
