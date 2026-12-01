import { NavLink, Route, Routes } from 'react-router-dom'
import { DetailPage } from './pages/DetailPage'
import { InboxPage } from './pages/InboxPage'
import { RequestFormPage } from './pages/RequestFormPage'
import { RoleSelect } from './role'

export default function App() {
  return (
    <div>
      <header>
        <div>
          <h1>Purchase approval</h1>
          <p>Requests move through a fixed status list. The next step is decided in code.</p>
        </div>
        <RoleSelect />
      </header>
      <nav>
        <NavLink to="/" end>Request</NavLink>
        <NavLink to="/inbox">Inbox</NavLink>
      </nav>
      <main>
        <Routes>
          <Route path="/" element={<RequestFormPage />} />
          <Route path="/requests/:id/edit" element={<RequestFormPage />} />
          <Route path="/inbox" element={<InboxPage />} />
          <Route path="/requests/:id" element={<DetailPage />} />
        </Routes>
      </main>
    </div>
  )
}
