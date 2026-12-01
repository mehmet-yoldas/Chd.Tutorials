import { NavLink, Route, Routes, useLocation } from 'react-router-dom'
import { DesignerPage } from './pages/DesignerPage'
import { DetailPage } from './pages/DetailPage'
import { InboxPage } from './pages/InboxPage'
import { RequestFormPage } from './pages/RequestFormPage'
import { RoleSelect, useRole } from './role'

export default function App() {
  const { role } = useRole()
  const design = useLocation().pathname === '/design'
  return (
    <div className={design ? 'shell design' : 'shell'}>
      <header>
        <div>
          <h1>Purchase approval</h1>
          <p>The same screens. The general manager draws the workflow in Designer, and Save stores it in the database.</p>
        </div>
        <div className="header-tools">
          <nav>
            <NavLink to="/" end>Request</NavLink>
            <NavLink to="/inbox">Inbox</NavLink>
            {role === 'GeneralManager' && <NavLink to="/design">Designer</NavLink>}
          </nav>
          <RoleSelect />
        </div>
      </header>
      <main>
        <Routes>
          <Route path="/" element={<RequestFormPage />} />
          <Route path="/requests/:id/edit" element={<RequestFormPage />} />
          <Route path="/inbox" element={<InboxPage />} />
          <Route path="/requests/:id" element={<DetailPage />} />
          <Route path="/design" element={<DesignerPage />} />
        </Routes>
      </main>
    </div>
  )
}
