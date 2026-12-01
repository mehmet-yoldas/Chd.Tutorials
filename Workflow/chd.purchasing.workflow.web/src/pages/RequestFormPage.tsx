import { FormEvent, useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { purchasingApi } from '../api'
import { useRole } from '../role'
import { PurchaseRequest, SaveRequest } from '../types'

const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const empty: SaveRequest = {
  title: '',
  description: '',
  amount: 0,
  department: 'IT',
  category: 'Office',
  isUrgent: false,
  isInternational: false
}

export function RequestFormPage() {
  const { id } = useParams()
  const editing = Number(id)
  const navigate = useNavigate()
  const { role } = useRole()
  const [form, setForm] = useState<SaveRequest>(empty)
  const [requests, setRequests] = useState<PurchaseRequest[]>([])
  const [error, setError] = useState('')

  useEffect(() => {
    purchasingApi.requests().then(setRequests).catch(() => setError('The request list did not load.'))
    if (!editing) {
      setForm(empty)
      return
    }
    purchasingApi.detail(editing).then(detail => {
      const request = detail.request
      setForm({
        title: request.title,
        description: request.description,
        amount: request.amount,
        department: request.department,
        category: request.category,
        isUrgent: request.isUrgent,
        isInternational: request.isInternational
      })
    }).catch(() => setError('That request did not load.'))
  }, [editing, role])

  function set<K extends keyof SaveRequest>(key: K, value: SaveRequest[K]) {
    setForm(current => ({ ...current, [key]: value }))
  }

  async function onSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    try {
      const saved = editing
        ? await purchasingApi.update(editing, form)
        : await purchasingApi.create(form)
      if (!editing) setForm(empty)
      navigate(`/requests/${saved.id}`)
    } catch {
      setError('The request did not save.')
    }
  }

  return (
    <section>
      <form onSubmit={onSubmit}>
        <input value={form.title} required maxLength={80} placeholder="Title" onChange={event => set('title', event.target.value)} />
        <input value={form.description} maxLength={200} placeholder="Description" onChange={event => set('description', event.target.value)} />
        <input type="number" min="1" step="1" required placeholder="Amount" value={form.amount || ''} onChange={event => set('amount', Number(event.target.value))} />
        <select value={form.department} onChange={event => set('department', event.target.value)}>
          {['IT', 'Sales', 'Finance', 'HR', 'Marketing'].map(item => <option key={item}>{item}</option>)}
        </select>
        <select value={form.category} onChange={event => set('category', event.target.value)}>
          {['IT', 'Office', 'Travel', 'Services'].map(item => <option key={item}>{item}</option>)}
        </select>
        <label><input type="checkbox" checked={form.isUrgent} onChange={event => set('isUrgent', event.target.checked)} /> Urgent</label>
        <label><input type="checkbox" checked={form.isInternational} onChange={event => set('isInternational', event.target.checked)} /> International</label>
        <button type="submit">{editing ? 'Save' : 'Create draft'}</button>
      </form>
      <table>
        <thead>
          <tr>
            <th>Title</th>
            <th>Department</th>
            <th>Amount</th>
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
              <td className={`status ${request.status}`}>{request.status}</td>
              <td className="actions">
                <Link to={`/requests/${request.id}`}>Open</Link>
                {request.actions.includes('edit') && <Link to={`/requests/${request.id}/edit`}>Edit</Link>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <p className="message">{error}</p>
    </section>
  )
}
