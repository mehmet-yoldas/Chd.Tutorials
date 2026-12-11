import { CSSProperties, FormEvent, useEffect, useState } from 'react'

type Column = { name: string; key: boolean }
type TableInfo = { name: string; title: string; columns: Column[] }
type Row = Record<string, string | number | null>

const foreignKeys: Record<string, string> = {
  authentication_type_id: 'authentication_type',
  user_id: 'user',
  role_id: 'role',
  application_id: 'application',
}
const optionalForeignKeys = new Set(['authentication_type_id'])

export default function App() {
  const [tables, setTables] = useState<TableInfo[]>([])
  const [selected, setSelected] = useState<TableInfo | null>(null)
  const [rows, setRows] = useState<Row[]>([])
  const [lookups, setLookups] = useState<Record<string, Row[]>>({})
  const [draft, setDraft] = useState<Row | null>(null)
  const [message, setMessage] = useState('')

  useEffect(() => {
    void call('/api/tables').then(async response => {
      if (!response.ok) return
      const list = await response.json() as TableInfo[]
      setTables(list)
      setSelected(list[0] ?? null)
    })
    void loadLookups().then(setLookups)
  }, [])

  useEffect(() => {
    if (!selected) return
    setDraft(null)
    setMessage('')
    void load(selected.name).then(setRows)
  }, [selected])

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!selected || !draft) return
    const body: Record<string, string> = {}
    for (const column of selected.columns) {
      if (column.key) continue
      const value = draft[column.name]
      body[column.name] = value == null ? '' : String(value)
    }
    const id = draft.id
    const response = id
      ? await call('/api/rows/' + selected.name + '/' + id, { method: 'PUT', json: body })
      : await call('/api/rows/' + selected.name, { method: 'POST', json: body })
    if (!response.ok) {
      setMessage(await response.text())
      return
    }
    setMessage('')
    setDraft(null)
    const next = await load(selected.name)
    setRows(next)
    if (lookupTables.has(selected.name)) setLookups(current => ({ ...current, [selected.name]: next }))
  }

  async function remove(row: Row) {
    if (!selected || row.id == null) return
    const response = await call('/api/rows/' + selected.name + '/' + row.id, { method: 'DELETE' })
    if (!response.ok) {
      setMessage(await response.text())
      return
    }
    setMessage('')
    setDraft(null)
    const next = await load(selected.name)
    setRows(next)
    if (lookupTables.has(selected.name)) setLookups(current => ({ ...current, [selected.name]: next }))
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'Arial, sans-serif' }}>
      <LibraryBanner />
      <div style={{ display: 'flex', flex: 1, minHeight: 0 }}>
        <aside style={{ width: '250px', backgroundColor: '#2c3e50', color: 'white', padding: '20px' }}>
          <h1 style={{ fontSize: '20px', margin: '0 0 8px' }}>Chd Identity Server</h1>
          <p style={{ margin: '0 0 24px', fontSize: '14px', color: '#d5dde6' }}>
            service_authorization_db
          </p>
          <nav>
            {tables.map(table => (
              <button key={table.name} onClick={() => setSelected(table)} style={navButton(selected?.name === table.name)}>
                {table.title}
              </button>
            ))}
          </nav>
          <a href="http://localhost:3363" style={{ display: 'block', marginTop: '24px', color: '#d5dde6' }}>
            Office doors
          </a>
        </aside>
        <main style={{ flex: 1, overflow: 'auto', backgroundColor: '#f5f5f5', padding: '28px' }}>
          {!selected && <p>Starting the API...</p>}
          {selected && (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <h2 style={{ marginTop: 0 }}>{selected.title}</h2>
                <button type="button" style={primary} onClick={() => { setMessage(''); setDraft(empty(selected, lookups)) }}>New row</button>
              </div>
              <p style={{ color: '#3d4654' }}>
                These rows open the office pages. The password is the same as the name. <strong>admin</strong> opens every page. <strong>clerk</strong> Orders, <strong>accountant</strong> Payroll, <strong>keeper</strong> Supplies, <strong>desk</strong> Notices, <strong>lead</strong> Orders and Payroll. <strong>reader</strong> can see Notices and cannot add or edit a row. Application <strong>Office</strong>. Add a user or a role here, then sign in on the office screen again.
              </p>
              {message && <p style={{ color: '#9b2c2c' }}>{message}</p>}
              <table style={{ borderCollapse: 'collapse', background: 'white', minWidth: '640px' }}>
                <thead>
                  <tr>
                    {selected.columns.map(column => <th key={column.name}>{column.name}</th>)}
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map(row => (
                    <tr key={String(row.id)}>
                      {selected.columns.map(column => <td key={column.name}>{show(column, row[column.name], lookups)}</td>)}
                      <td>
                        <button type="button" style={quiet} onClick={() => { setMessage(''); setDraft({ ...row }) }}>Edit</button>
                        <button type="button" style={{ ...quiet, marginLeft: '8px' }} onClick={() => void remove(row)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {draft && (
                <form onSubmit={event => void save(event)} style={{ display: 'grid', gap: '10px', maxWidth: '420px', marginTop: '20px' }}>
                  {selected.columns.filter(column => !column.key || draft.id != null).map(column => {
                    const source = foreignKeys[column.name]
                    const options = source ? lookups[source] ?? [] : []
                    return (
                      <label key={column.name} style={{ display: 'grid', gap: '4px', color: '#3d4654' }}>
                        {column.name}
                        {source ? (
                          <select
                            value={draft[column.name] == null ? '' : String(draft[column.name])}
                            onChange={event => setDraft({ ...draft, [column.name]: event.target.value })}
                            style={field}
                          >
                            {optionalForeignKeys.has(column.name) && <option value="">—</option>}
                            {options.map(option => (
                              <option key={String(option.id)} value={String(option.id)}>{optionName(option)}</option>
                            ))}
                          </select>
                        ) : (
                          <input
                            value={draft[column.name] == null ? '' : String(draft[column.name])}
                            readOnly={column.key}
                            onChange={event => setDraft({ ...draft, [column.name]: event.target.value })}
                            style={field}
                          />
                        )}
                      </label>
                    )
                  })}
                  <div style={{ display: 'flex', gap: '8px' }}>
                    <button type="submit" style={primary}>{draft.id == null ? 'Add' : 'Save'}</button>
                    <button type="button" style={quiet} onClick={() => setDraft(null)}>Cancel</button>
                  </div>
                </form>
              )}
            </>
          )}
        </main>
      </div>
    </div>
  )
}

const lookupTables = new Set(Object.values(foreignKeys))

async function loadLookups(): Promise<Record<string, Row[]>> {
  const names = [...lookupTables]
  const lists = await Promise.all(names.map(name => load(name)))
  return Object.fromEntries(names.map((name, index) => [name, lists[index]]))
}

function empty(table: TableInfo, lookups: Record<string, Row[]>): Row {
  const row: Row = {}
  for (const column of table.columns) {
    if (column.key) continue
    const source = foreignKeys[column.name]
    const first = source && !optionalForeignKeys.has(column.name) ? lookups[source]?.[0] : null
    row[column.name] = first?.id == null ? '' : String(first.id)
  }
  return row
}

function optionName(row: Row) {
  if (row.name != null && row.name !== '') return String(row.name)
  return String(row.id)
}

function show(column: Column, value: string | number | null | undefined, lookups: Record<string, Row[]>) {
  if (value == null || value === '') return '—'
  const source = foreignKeys[column.name]
  if (source) {
    const match = lookups[source]?.find(row => String(row.id) === String(value))
    if (match) return optionName(match)
  }
  return String(value)
}

async function load(name: string): Promise<Row[]> {
  const response = await call('/api/rows/' + name)
  if (!response.ok) return []
  return response.json()
}

async function call(path: string, options?: { method?: string; json?: unknown }) {
  const headers: Record<string, string> = {}
  let body: string | undefined
  if (options?.json !== undefined) {
    headers['Content-Type'] = 'application/json'
    body = JSON.stringify(options.json)
  }
  return fetch(path, { method: options?.method ?? 'GET', headers, body })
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
                {item.usedHere && <span style={{ color: item.lineColor, fontWeight: 650 }}>{`This tutorial is built with ${item.name}. `}</span>}
                {item.line}
              </span>
            </a>
          ))}
        </aside>
      </div>
    </div>
  )
}

const outsidePackages: { name: string; usedHere?: boolean; lineColor?: string; line: string; href: string }[] = [
  { name: 'Chd.Security', usedHere: true, lineColor: '#1b7a43', line: 'One call turns on JWT. Login returns a token. A role on the page decides who can open it.', href: 'https://www.nuget.org/packages/Chd.Security' },
  { name: 'Chd.Migrations', usedHere: true, lineColor: '#1b7a43', line: 'You version the schema in C# with Up and Down. The same migration runs on PostgreSQL, SQL Server, Oracle, and SQLite.', href: 'https://www.nuget.org/packages/Chd.Migrations' },
  { name: 'Chd.AutoUI', line: 'You write the screen in C# and import one React package.', href: 'https://www.nuget.org/packages/Chd.AutoUI' },
  { name: 'Chd.Mapping.Roslyn', line: 'Maps two objects. Expressions the compiler can reject become implicit operators, so you assign one object to the other directly.', href: 'https://www.nuget.org/packages/Chd.Mapping.Roslyn' },
  { name: 'Chd.Logging', line: 'A compile-time aspect logs the call to Graylog and to a file. You add one attribute, and the call does not give up speed.', href: 'https://www.nuget.org/packages/Chd.Logging' },
  { name: 'Chd.Caching', line: 'One attribute caches the method in Redis. The next call returns the stored result, and a hit stays fast.', href: 'https://www.nuget.org/packages/Chd.Caching' },
  { name: 'Chd.Workflow', line: 'You draw the flow, start an instance, and approve the waiting step. The definition and the running instance stay in the database.', href: 'https://www.nuget.org/packages/Chd.Workflow' },
  { name: 'Chd.Min.IO', line: 'A helper library that transfers your files quickly over the Amazon S3 protocol.', href: 'https://www.nuget.org/packages/Chd.Min.IO' },
]

function navButton(selected: boolean): CSSProperties {
  return {
    display: 'block', width: '100%', padding: '10px 12px', marginBottom: '6px',
    backgroundColor: selected ? '#1f6f54' : 'transparent', color: 'white', border: 'none',
    borderRadius: '8px', textAlign: 'left', cursor: 'pointer', fontSize: '15px', fontWeight: selected ? 600 : 500,
  }
}

const field: CSSProperties = { padding: '8px 10px', border: '1px solid #d7c7a3', borderRadius: '6px', background: 'white' }
const primary: CSSProperties = { padding: '8px 16px', backgroundColor: '#1f6f54', color: 'white', border: 'none', borderRadius: '6px', cursor: 'pointer' }
const quiet: CSSProperties = { padding: '4px 10px', background: 'white', border: '1px solid #c4b49a', borderRadius: '6px', cursor: 'pointer' }
