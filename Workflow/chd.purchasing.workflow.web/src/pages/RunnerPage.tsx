import { FormEvent, useEffect, useMemo, useState } from 'react'
import { WorkflowClient, WorkflowInbox, WorkflowRunner } from 'qp-workflow-react'
import { useRole } from '../role'
import { Role } from '../types'

const actors: Record<Role, string> = {
  Employee: 'Ayse Yilmaz',
  ITSecurity: 'Kerem Aslan',
  DeptManager: 'Mehmet Demir',
  Finance: 'Zeynep Kaya',
  GeneralManager: 'Selim Arslan'
}

const departments = ['IT', 'Sales', 'Finance', 'HR', 'Marketing']
const categories = ['IT', 'Office', 'Travel', 'Services']

type Started = { id: number; workflowInstanceId?: string | null }
type Step = {
  instance?: { data?: Record<string, unknown> }
  currentNode?: { title?: string; name?: string }
  availableActions: { action: string; label?: string }[]
}

export function RunnerPage() {
  const { role } = useRole()
  const headers = useMemo(() => ({
    'X-Workflow-User': actors[role],
    'X-Workflow-Roles': role
  }), [role])
  const client = useMemo(() => new WorkflowClient({ apiUrl: '/api/workflow', headers }), [headers])
  const [title, setTitle] = useState('Test request')
  const [amount, setAmount] = useState(8000)
  const [department, setDepartment] = useState('Sales')
  const [category, setCategory] = useState('Office')
  const [isUrgent, setUrgent] = useState(false)
  const [isInternational, setInternational] = useState(false)
  const [instanceId, setInstanceId] = useState('')
  const [step, setStep] = useState<Step | null>(null)
  const [refresh, setRefresh] = useState(0)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!instanceId) {
      setStep(null)
      return
    }
    let gone = false
    client.getState(instanceId)
      .then(state => { if (!gone) setStep(state) })
      .catch(() => { if (!gone) setError('The current step did not load.') })
    return () => { gone = true }
  }, [client, instanceId, refresh])

  const actions = useMemo(() => {
    const seen = new Set<string>()
    return (step?.availableActions ?? []).filter(action => {
      const key = action.action.toLowerCase()
      if (seen.has(key)) return false
      seen.add(key)
      return true
    })
  }, [step])

  async function start(event: FormEvent) {
    event.preventDefault()
    setError('')
    try {
      const created = await employee('/api/requests', 'POST', {
        title,
        description: 'Started from Runner.',
        amount,
        department,
        category,
        isUrgent,
        isInternational
      })
      const submitted = await employee(`/api/requests/${created.id}/submit`, 'POST')
      const id = submitted.workflowInstanceId || await newestInstance()
      if (!id) throw new Error('missing instance')
      setInstanceId(id)
      setRefresh(value => value + 1)
    } catch {
      setError('The request did not start.')
    }
  }

  async function act(action: string) {
    setError('')
    const requestId = Number(step?.instance?.data?.requestId)
    try {
      if (requestId) {
        const response = await fetch(`/api/requests/${requestId}/${action}`, {
          method: 'POST',
          headers: {
            'X-Role': role,
            ...(action === 'submit' ? {} : { 'Content-Type': 'application/json' })
          },
          body: action === 'submit' ? undefined : JSON.stringify({ note: '' })
        })
        if (!response.ok) throw new Error(action)
      } else {
        await client.transition(instanceId, action)
      }
      setRefresh(value => value + 1)
    } catch {
      setError('This role cannot take that action on the current step.')
    }
  }

  const nodeTitle = step?.currentNode?.title || step?.currentNode?.name

  return (
    <section className="runner-page">
      <p>Start files the request as Ayşe Yılmaz. Switch Role to the person on the current step, then press the action.</p>
      <form onSubmit={start}>
        <input value={title} onChange={event => setTitle(event.target.value)} placeholder="Title" />
        <input type="number" value={amount} onChange={event => setAmount(Number(event.target.value))} />
        <select value={department} onChange={event => setDepartment(event.target.value)}>
          {departments.map(item => <option key={item}>{item}</option>)}
        </select>
        <select value={category} onChange={event => setCategory(event.target.value)}>
          {categories.map(item => <option key={item}>{item}</option>)}
        </select>
        <label><input type="checkbox" checked={isUrgent} onChange={event => setUrgent(event.target.checked)} /> Urgent</label>
        <label><input type="checkbox" checked={isInternational} onChange={event => setInternational(event.target.checked)} /> International</label>
        <button type="submit">Start</button>
      </form>
      <div className="runner">
        <WorkflowInbox
          apiUrl="/api/workflow"
          headers={headers}
          theme="light"
          definitionId="purchase-approval"
          selectedId={instanceId}
          refreshToken={refresh}
          onSelect={row => setInstanceId(row.id)}
        />
        {instanceId && (
          <div>
            <WorkflowRunner
              key={`${instanceId}-${role}`}
              apiUrl="/api/workflow"
              headers={headers}
              instanceId={instanceId}
              theme="light"
              onCompleted={() => setRefresh(value => value + 1)}
              onTransition={() => setRefresh(value => value + 1)}
            />
            {nodeTitle && <p>{actors[role]} is on {nodeTitle}.</p>}
            <div className="runner-actions">
              {actions.map(action => (
                <button key={action.action} type="button" onClick={() => void act(action.action)}>
                  {action.label || action.action}
                </button>
              ))}
            </div>
          </div>
        )}
      </div>
      <p className="message">{error}</p>
    </section>
  )
}

async function employee(url: string, method: string, body?: unknown): Promise<Started> {
  const response = await fetch(url, {
    method,
    headers: {
      'X-Role': 'Employee',
      ...(body ? { 'Content-Type': 'application/json' } : {})
    },
    body: body ? JSON.stringify(body) : undefined
  })
  if (!response.ok) throw new Error(url)
  return response.json()
}

async function newestInstance() {
  const rows = await new WorkflowClient({ apiUrl: '/api/workflow' }).getInstances({ definitionId: 'purchase-approval' })
  return rows
    .slice()
    .sort((left, right) => (right.updatedAt || right.createdAt).localeCompare(left.updatedAt || left.createdAt))[0]?.id
}
