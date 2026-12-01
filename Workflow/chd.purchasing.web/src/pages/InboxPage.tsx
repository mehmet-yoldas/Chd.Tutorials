import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { purchasingApi } from '../api'
import { useRole } from '../role'
import { PurchaseRequest } from '../types'

const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })

export function InboxPage() {
  const { role } = useRole()
  const [requests, setRequests] = useState<PurchaseRequest[]>([])
  const [error, setError] = useState('')

  useEffect(() => {
    purchasingApi.inbox()
      .then(setRequests)
      .catch(() => setError('The inbox did not load.'))
  }, [role])

  return (
    <section>
      <p>{role} sees the requests waiting on this role.</p>
      <table>
        <thead>
          <tr>
            <th>Title</th>
            <th>Department</th>
            <th>Amount</th>
            <th>Flags</th>
            <th>Status</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {requests.map(request => (
            <tr key={request.id}>
              <td>{request.title}</td>
              <td>{request.department}</td>
              <td>{money.format(request.amount)}</td>
              <td>{[request.isUrgent ? 'Urgent' : '', request.isInternational ? 'International' : '', request.isRevision ? 'Revision' : ''].filter(Boolean).join(', ')}</td>
              <td className={`status ${request.status}`}>{request.status}</td>
              <td className="actions"><Link to={`/requests/${request.id}`}>Open</Link></td>
            </tr>
          ))}
        </tbody>
      </table>
      {requests.length === 0 && <p>Nothing is waiting.</p>}
      <p className="message">{error}</p>
    </section>
  )
}
