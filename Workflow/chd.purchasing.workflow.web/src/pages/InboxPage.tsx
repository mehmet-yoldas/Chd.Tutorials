import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { WorkflowClient, WorkflowInbox } from 'qp-workflow-react'
import { purchasingApi } from '../api'
import { useRole } from '../role'
import { PurchaseRequest, Role } from '../types'

const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })

const actors: Record<Role, string> = {
  Employee: 'Ayse Yilmaz',
  ITSecurity: 'Kerem Aslan',
  DeptManager: 'Mehmet Demir',
  Finance: 'Zeynep Kaya',
  GeneralManager: 'Selim Arslan'
}

const addInboxSnippet = `import { WorkflowInbox } from 'qp-workflow-react'

<WorkflowInbox
  apiUrl="/api/workflow"
  headers={{ 'X-Workflow-User': user, 'X-Workflow-Roles': role }}
  theme="light"
  definitionId="purchase-approval"
  onSelect={row => openRequest(row.id)}
/>`

export function InboxPage() {
  const { role } = useRole()
  const navigate = useNavigate()
  const [requests, setRequests] = useState<PurchaseRequest[]>([])
  const [error, setError] = useState('')
  const headers = useMemo(() => ({
    'X-Workflow-User': actors[role],
    'X-Workflow-Roles': role
  }), [role])
  const client = useMemo(() => new WorkflowClient({ apiUrl: '/api/workflow', headers }), [headers])

  useEffect(() => {
    purchasingApi.inbox()
      .then(setRequests)
      .catch(() => setError('The inbox did not load.'))
  }, [role])

  async function openInstance(instanceId: string) {
    try {
      const state = await client.getState(instanceId)
      const requestId = state.instance?.data?.requestId
      if (requestId == null) return
      navigate(`/requests/${requestId}`)
    } catch {
      setError('That workflow instance did not open.')
    }
  }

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
      <div className="library-inbox">
        <h3>qp-workflow-react WorkflowInbox</h3>
        <p>This panel is the inbox from the package. A host app can drop it in instead of building the table above. Open still goes to the purchase request.</p>
        <WorkflowInbox
          apiUrl="/api/workflow"
          headers={headers}
          theme="light"
          definitionId="purchase-approval"
          onSelect={row => void openInstance(row.id)}
        />
        <details>
          <summary>How to add</summary>
          <pre>{addInboxSnippet}</pre>
        </details>
      </div>
    </section>
  )
}
