import { useEffect, useState } from 'react'
import { NavLink, Navigate, Route, Routes, useLocation, useSearchParams } from 'react-router-dom'
import { DesignerPage } from './pages/DesignerPage'
import { DetailPage } from './pages/DetailPage'
import { InboxPage } from './pages/InboxPage'
import { RequestFormPage } from './pages/RequestFormPage'
import { RoleSelect, useRole } from './role'

function RequestsOpen() {
  const [params] = useSearchParams()
  const requestId = params.get('requestId')
  const instanceId = params.get('workflowInstanceId')
  const [id, setId] = useState(requestId)

  useEffect(() => {
    if (requestId || !instanceId) return
    let gone = false
    fetch(`/api/workflow/instances/${instanceId}/state`)
      .then(response => response.json())
      .then(state => {
        const found = state.instance?.data?.requestId
        if (!gone && found != null) setId(String(found))
      })
      .catch(() => { if (!gone) setId('') })
    return () => { gone = true }
  }, [instanceId, requestId])

  if (id) return <Navigate to={`/requests/${id}`} replace />
  if (!instanceId) return <Navigate to="/" replace />
  return <p>Opening the request…</p>
}

export default function App() {
  const { role } = useRole()
  const design = useLocation().pathname === '/design'
  return (
    <div className={design ? 'shell design' : 'shell'}>
      <header>
        <div>
          <h1>Purchase approval</h1>
          <p>The general manager draws the workflow in Designer. Request, inbox, and the request page walk that same definition.</p>
        </div>
        <RoleSelect />
      </header>
      <nav>
        <NavLink to="/" end>Request</NavLink>
        <NavLink to="/inbox">Inbox</NavLink>
        {role === 'GeneralManager' && <NavLink to="/design">Designer</NavLink>}
      </nav>
      <main>
        <Routes>
          <Route path="/" element={<RequestFormPage />} />
          <Route path="/requests/:id/edit" element={<RequestFormPage />} />
          <Route path="/inbox" element={<InboxPage />} />
          <Route path="/requests" element={<RequestsOpen />} />
          <Route path="/requests/:id" element={<DetailPage />} />
          <Route path="/design" element={<DesignerPage />} />
        </Routes>
      </main>
    </div>
  )
}
