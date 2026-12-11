import { CSSProperties, FormEvent, useEffect, useState } from 'react'

type Session = { userName: string; roles: string[] }
type Item = { id: number; title: string; detail: string }
type Door = 'orders' | 'payroll' | 'supplies' | 'notices'
const doors: { key: Door; title: string; role: string; viewRole?: string }[] = [
  { key: 'orders', title: 'Orders', role: 'Orders' },
  { key: 'payroll', title: 'Payroll', role: 'Payroll' },
  { key: 'supplies', title: 'Supplies', role: 'Supplies' },
  { key: 'notices', title: 'Notices', role: 'Notices', viewRole: 'Reader' },
]

function emptyLists(): Record<Door, Item[]> {
  return { orders: [], payroll: [], supplies: [], notices: [] }
}

export default function App() {
  const [session, setSession] = useState<Session | null>(null)
  const [ready, setReady] = useState(false)
  const [message, setMessage] = useState('')
  const [lists, setLists] = useState(emptyLists)
  const [draft, setDraft] = useState<{ door: Door; item: Item } | null>(null)

  useEffect(() => {
    const token = sessionStorage.getItem('office-token')
    if (!token) {
      setReady(true)
      return
    }
    void call('/api/session').then(async response => {
      if (response.ok) setSession(await response.json())
      else sessionStorage.removeItem('office-token')
      setReady(true)
    })
  }, [])

  useEffect(() => {
    if (!session) return
    for (const door of doors) {
      const canOpen = session.roles.includes(door.role) || (door.viewRole != null && session.roles.includes(door.viewRole))
      if (!canOpen) continue
      void call('/api/' + door.key).then(async response => {
        if (!response.ok) return
        const items = await response.json() as Item[]
        setLists(current => ({ ...current, [door.key]: items }))
      })
    }
  }, [session])

  async function signIn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setMessage('')
    const response = await call('/api/session', {
      method: 'POST',
      json: {
        userName: form.get('userName'),
        password: form.get('password'),
        applicationName: form.get('applicationName'),
      },
    })
    if (!response.ok) {
      setMessage('Identity server did not issue a token for that account.')
      return
    }
    const body = await response.json()
    sessionStorage.setItem('office-token', body.token)
    const current = await call('/api/session')
    if (current.ok) setSession(await current.json())
  }

  function signOut() {
    sessionStorage.removeItem('office-token')
    setSession(null)
    setLists(emptyLists())
    setDraft(null)
    setMessage('')
  }

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!draft) return
    const path = '/api/' + draft.door
    const body = { title: draft.item.title, detail: draft.item.detail }
    const response = draft.item.id
      ? await call(path + '/' + draft.item.id, { method: 'PUT', json: body })
      : await call(path, { method: 'POST', json: body })
    if (!response.ok) {
      setMessage(await response.text())
      return
    }
    setDraft(null)
    setMessage('')
    await reload(draft.door)
  }

  async function remove(door: Door, item: Item) {
    const response = await call('/api/' + door + '/' + item.id, { method: 'DELETE' })
    if (!response.ok) {
      setMessage(await response.text())
      return
    }
    setDraft(null)
    setMessage('')
    await reload(door)
  }

  async function reload(door: Door) {
    const response = await call('/api/' + door)
    if (!response.ok) return
    const items = await response.json() as Item[]
    setLists(current => ({ ...current, [door]: items }))
  }

  const roles = session?.roles ?? []

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'Arial, sans-serif' }}>
      <LibraryBanner />
      <main style={{ flex: 1, overflow: 'auto', backgroundColor: '#f5f5f5', padding: '28px' }}>
        {!ready && <p>Starting the API...</p>}
        {ready && !session && (
          <div style={{ maxWidth: '560px' }}>
            <h2 style={{ marginTop: 0 }}>Office doors</h2>
            <p style={{ color: '#3d4654', lineHeight: 1.5 }}>
              The password is the same as the name. Application <strong>Office</strong>.
              <strong>admin</strong> opens every page. <strong>clerk</strong> Orders, <strong>accountant</strong> Payroll, <strong>keeper</strong> Supplies, <strong>desk</strong> Notices, <strong>lead</strong> Orders and Payroll.
              <strong> reader</strong> can see Notices and cannot add or edit a row.
              Change a role at <a href="http://localhost:3365">Chd Identity Server</a>, then sign in again.
            </p>
            <form onSubmit={event => void signIn(event)} style={{ display: 'grid', gap: '10px', maxWidth: '320px' }}>
              <input name="userName" placeholder="Name" defaultValue="admin" required style={field} />
              <input name="password" type="password" placeholder="Password" defaultValue="admin" required style={field} />
              <input name="applicationName" placeholder="Application" defaultValue="Office" required style={field} />
              <button type="submit" style={primary}>Sign in</button>
            </form>
            {message && <p style={{ color: '#9b2c2c' }}>{message}</p>}
          </div>
        )}
        {ready && session && (
          <div style={{ display: 'grid', gap: '28px' }}>
            <div>
              <h2 style={{ marginTop: 0 }}>{session.userName}</h2>
              <p style={{ color: '#3d4654' }}>Roles on the token: {roles.join(', ') || 'none'}</p>
              <button type="button" style={quiet} onClick={signOut}>Sign out</button>
            </div>
            {doors.map(door => {
              const canEdit = roles.includes(door.role)
              const open = canEdit || (door.viewRole != null && roles.includes(door.viewRole))
              return (
                <DoorTable
                  key={door.key}
                  title={door.title}
                  open={open}
                  canEdit={canEdit}
                  items={lists[door.key]}
                  draft={draft?.door === door.key ? draft.item : null}
                  onNew={() => setDraft({ door: door.key, item: { id: 0, title: '', detail: '' } })}
                  onEdit={item => setDraft({ door: door.key, item: { ...item } })}
                  onDelete={item => void remove(door.key, item)}
                  onChange={item => setDraft({ door: door.key, item })}
                  onSave={event => void save(event)}
                />
              )
            })}
            {message && <p style={{ color: '#9b2c2c' }}>{message}</p>}
          </div>
        )}
      </main>
    </div>
  )
}

function DoorTable(props: {
  title: string
  open: boolean
  canEdit: boolean
  items: Item[]
  draft: Item | null
  onNew: () => void
  onEdit: (item: Item) => void
  onDelete: (item: Item) => void
  onChange: (item: Item) => void
  onSave: (event: FormEvent) => void
}) {
  return (
    <section>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <h3 style={{ margin: 0 }}>{props.title}</h3>
        {props.canEdit && <button type="button" style={primary} onClick={props.onNew}>New row</button>}
      </div>
      {!props.open && <p style={{ color: '#3d4654' }}>This role is not on the token.</p>}
      {props.open && !props.canEdit && <p style={{ color: '#3d4654' }}>View only. This role cannot add or edit a row.</p>}
      {props.open && (
        <table style={{ borderCollapse: 'collapse', background: 'white', minWidth: '520px', marginTop: '12px' }}>
          <thead>
            <tr>
              <th>title</th>
              <th>detail</th>
              {props.canEdit && <th></th>}
            </tr>
          </thead>
          <tbody>
            {props.items.map(item => (
              <tr key={item.id}>
                <td>{item.title}</td>
                <td>{item.detail}</td>
                {props.canEdit && (
                  <td>
                    <button type="button" style={quiet} onClick={() => props.onEdit(item)}>Edit</button>
                    <button type="button" style={{ ...quiet, marginLeft: '8px' }} onClick={() => props.onDelete(item)}>Delete</button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {props.canEdit && props.draft && (
        <form onSubmit={props.onSave} style={{ display: 'grid', gap: '10px', maxWidth: '360px', marginTop: '12px' }}>
          <input value={props.draft.title} placeholder="Title" onChange={event => props.onChange({ ...props.draft!, title: event.target.value })} style={field} />
          <input value={props.draft.detail} placeholder="Detail" onChange={event => props.onChange({ ...props.draft!, detail: event.target.value })} style={field} />
          <button type="submit" style={primary}>Save</button>
        </form>
      )}
    </section>
  )
}

async function call(path: string, options?: { method?: string; json?: unknown }) {
  const headers: Record<string, string> = {}
  const token = sessionStorage.getItem('office-token')
  if (token) headers.Authorization = 'Bearer ' + token
  let body: string | undefined
  if (options?.json !== undefined) {
    headers['Content-Type'] = 'application/json'
    body = JSON.stringify(options.json)
  }
  return fetch('http://localhost:3366' + path, { method: options?.method ?? 'GET', headers, body })
}

function LibraryBanner() {
  return (
    <div style={{ display: 'flex', gap: '16px', alignItems: 'stretch', backgroundColor: '#0c1e36', padding: '12px 16px', flexShrink: 0 }}>
      <a href="https://www.nuget.org/profiles/mehmetyoldas" target="_blank" rel="noreferrer" title="Chd packages on NuGet" style={{ flexShrink: 0, alignSelf: 'flex-start' }}>
        <img src="/chd_cover.gif" alt="Chd .NET Libraries on NuGet" style={{ width: '420px', height: 'auto', display: 'block', borderRadius: '8px' }} />
      </a>
      <div style={{ position: 'relative', flex: 1, minWidth: 0 }}>
        <aside style={{ position: 'absolute', inset: 0, boxSizing: 'border-box', backgroundColor: '#f7f4ec', color: '#1c2430', border: '2px solid #d7c7a3', borderRadius: '10px', padding: '10px 14px', overflowY: 'auto' }}>
          <div style={{ fontSize: '15px', fontWeight: 650, marginBottom: '10px' }}>NuGet packages that accelerate application development</div>
          {outsidePackages.map(item => (
            <a key={item.name} href={item.href} target="_blank" rel="noreferrer" style={{ display: 'block', color: '#3d4654', textDecoration: 'none', marginBottom: '8px', fontSize: '13px', lineHeight: 1.4 }}>
              <span style={{ color: '#0b57d0', fontWeight: 700 }}>{item.name}</span>
              <span>
                {' — '}
                {item.usedHere && <span style={{ color: '#1b7a43', fontWeight: 650 }}>{`This tutorial is built with ${item.name}. `}</span>}
                {item.line}
              </span>
            </a>
          ))}
        </aside>
      </div>
    </div>
  )
}

const outsidePackages = [
  { name: 'Chd.Security', usedHere: true, line: 'One call turns on JWT. Login returns a token. A role on the page decides who can open it.', href: 'https://www.nuget.org/packages/Chd.Security' },
  { name: 'Chd.Migrations', line: 'You version the schema in C# with Up and Down. The same migration runs on PostgreSQL, SQL Server, Oracle, and SQLite.', href: 'https://www.nuget.org/packages/Chd.Migrations' },
  { name: 'Chd.AutoUI', line: 'You write the screen in C# and import one React package.', href: 'https://www.nuget.org/packages/Chd.AutoUI' },
  { name: 'Chd.Mapping.Roslyn', line: 'Maps two objects. Expressions the compiler can reject become implicit operators, so you assign one object to the other directly.', href: 'https://www.nuget.org/packages/Chd.Mapping.Roslyn' },
  { name: 'Chd.Logging', line: 'A compile-time aspect logs the call to Graylog and to a file. You add one attribute, and the call does not give up speed.', href: 'https://www.nuget.org/packages/Chd.Logging' },
  { name: 'Chd.Caching', line: 'One attribute caches the method in Redis. The next call returns the stored result, and a hit stays fast.', href: 'https://www.nuget.org/packages/Chd.Caching' },
  { name: 'Chd.Workflow', line: 'You draw the flow, start an instance, and approve the waiting step. The definition and the running instance stay in the database.', href: 'https://www.nuget.org/packages/Chd.Workflow' },
  { name: 'Chd.Min.IO', line: 'A helper library that transfers your files quickly over the Amazon S3 protocol.', href: 'https://www.nuget.org/packages/Chd.Min.IO' },
]

const field: CSSProperties = { padding: '8px 10px', border: '1px solid #d7c7a3', borderRadius: '6px' }
const primary: CSSProperties = { padding: '8px 16px', backgroundColor: '#1f6f54', color: 'white', border: 'none', borderRadius: '6px', cursor: 'pointer' }
const quiet: CSSProperties = { padding: '8px 16px', background: 'white', border: '1px solid #c4b49a', borderRadius: '6px', cursor: 'pointer' }
