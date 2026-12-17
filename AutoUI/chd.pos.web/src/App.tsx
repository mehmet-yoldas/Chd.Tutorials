import React, { useState, useEffect } from 'react';
import { DynamicGrid } from './components/DynamicGrid';
import { DynamicForm } from './components/DynamicForm';
import { metadataService } from './services/api';
import { EntityMetadata } from './types/metadata';

function App() {
  const [entities, setEntities] = useState<EntityMetadata[]>([]);
  const [selectedEntity, setSelectedEntity] = useState<EntityMetadata | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [editId, setEditId] = useState<number | undefined>();
  const [waiting, setWaiting] = useState(true);
  const [userName, setUserName] = useState(demoUsers[0].name);
  const currentUser = demoUsers.find(user => user.name === userName) ?? demoUsers[0];

  useEffect(() => {
    let cancelled = false;

    const loadMetadata = async () => {
      for (let attempt = 0; attempt < 60 && !cancelled; attempt++) {
        try {
          const data = await metadataService.getAllMetadata();
          if (cancelled) return;
          setEntities(data);
          setSelectedEntity(current => current ?? (data.length > 0 ? data[0] : null));
          setWaiting(false);
          return;
        } catch (error) {
          console.error('Error loading metadata:', error);
          await new Promise(resolve => setTimeout(resolve, 1000));
        }
      }

      if (!cancelled) setWaiting(false);
    };

    loadMetadata();
    return () => {
      cancelled = true;
    };
  }, []);

  const handleEdit = (id: number) => {
    setEditId(id);
    setShowForm(true);
  };

  const handleSave = () => {
    setShowForm(false);
    setEditId(undefined);
  };

  const handleCancel = () => {
    setShowForm(false);
    setEditId(undefined);
  };

  const handleCreate = () => {
    setEditId(undefined);
    setShowForm(true);
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'Arial, sans-serif' }}>
      <div style={{ display: 'flex', gap: '16px', alignItems: 'stretch', backgroundColor: '#0c1e36', padding: '12px 16px', flexShrink: 0 }}>
        <a
          href="https://www.nuget.org/profiles/mehmetyoldas"
          target="_blank"
          rel="noreferrer"
          title="Chd packages on NuGet"
          style={{ flexShrink: 0, alignSelf: 'flex-start' }}
        >
          <img src="/chd_cover.gif" alt="Chd .NET Libraries on NuGet" style={{ width: '420px', height: 'auto', display: 'block', borderRadius: '8px' }} />
        </a>
        <div style={{ position: 'relative', flex: 1, minWidth: 0 }}>
        <aside style={{
          position: 'absolute',
          inset: 0,
          boxSizing: 'border-box',
          backgroundColor: '#f7f4ec',
          color: '#1c2430',
          border: '2px solid #d7c7a3',
          borderRadius: '10px',
          padding: '10px 14px',
          overflowY: 'auto'
        }}>
          <div style={{ fontSize: '15px', fontWeight: 650, color: '#1c2430', marginBottom: '10px', lineHeight: 1.35 }}>
            NuGet packages that accelerate application development
          </div>
          {outsidePackages.map(item => (
            <a
              key={item.name}
              href={item.href}
              target="_blank"
              rel="noreferrer"
              style={{ display: 'block', color: '#3d4654', textDecoration: 'none', marginBottom: '8px', fontSize: '13px', lineHeight: 1.4 }}
            >
              <span style={{ color: '#0b57d0', fontWeight: 700 }}>{item.name}</span>
              <span style={{ color: '#3d4654' }}>
                {' — '}
                {item.usedHere && (
                  <span style={{ color: item.lineColor, fontWeight: 650 }}>
                    {`This tutorial is built with ${item.name}. `}
                  </span>
                )}
                {item.line}
              </span>
            </a>
          ))}
        </aside>
        </div>
      </div>
      <div style={{ display: 'flex', flex: 1, minHeight: 0 }}>
      {/* Sidebar */}
      <div style={{ width: '250px', backgroundColor: '#2c3e50', color: 'white', padding: '20px' }}>
        <h1 style={{ fontSize: '20px', marginBottom: '30px' }}>CHD AutoUI POS</h1>
        <nav>
          {entities.map((entity) => {
            const label = menuLabel(entity.title);
            const selected = selectedEntity?.entityName === entity.entityName;
            return (
              <button
                key={entity.entityName}
                onClick={() => {
                  setSelectedEntity(entity);
                  setShowForm(false);
                }}
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  gap: '10px',
                  width: '100%',
                  padding: '10px 12px',
                  marginBottom: '6px',
                  backgroundColor: selected ? '#1f6f54' : 'transparent',
                  color: 'white',
                  border: 'none',
                  borderRadius: '8px',
                  textAlign: 'left',
                  cursor: 'pointer',
                  fontSize: '15px',
                  fontWeight: selected ? 600 : 500
                }}
              >
                <span style={{
                  width: '28px',
                  height: '28px',
                  borderRadius: '6px',
                  backgroundColor: selected ? '#2ecc71' : '#3d566e',
                  display: 'inline-flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  fontSize: '13px',
                  fontWeight: 700,
                  flexShrink: 0
                }}>
                  {label.charAt(0)}
                </span>
                {label}
              </button>
            );
          })}
        </nav>
      </div>

      {/* Main Content */}
      <div style={{ flex: 1, overflow: 'auto', backgroundColor: '#f5f5f5' }}>
        {waiting && (
          <div style={{ padding: '24px' }}>Starting the API...</div>
        )}
        {!waiting && selectedEntity && (
          <>
            {!showForm ? (
              <>
                <div style={{ display: 'flex', alignItems: 'center', gap: '12px', padding: '20px', borderBottom: '1px solid #ddd', backgroundColor: 'white' }}>
                  {allowed(selectedEntity.permissions?.create, currentUser.roles) && (
                    <button
                      onClick={handleCreate}
                      style={{
                        padding: '10px 20px',
                        backgroundColor: '#4CAF50',
                        color: 'white',
                        border: 'none',
                        borderRadius: '4px',
                        cursor: 'pointer',
                        fontSize: '14px'
                      }}
                    >
                      + Create New {selectedEntity.title}
                    </button>
                  )}
                  <label style={{ marginLeft: 'auto', display: 'flex', alignItems: 'center', gap: '8px', fontSize: '14px' }}>
                    User
                    <select
                      value={currentUser.name}
                      onChange={event => setUserName(event.target.value)}
                      style={{ padding: '8px 12px', fontSize: '14px' }}
                    >
                      {demoUsers.map(user => (
                        <option key={user.name} value={user.name}>{user.name}</option>
                      ))}
                    </select>
                  </label>
                </div>
                <DynamicGrid
                  metadata={selectedEntity}
                  endpoint={selectedEntity.route.replace('/', '')}
                  onEdit={handleEdit}
                  onDelete={() => {}}
                  canUpdate={allowed(selectedEntity.permissions?.update, currentUser.roles)}
                  canDelete={allowed(selectedEntity.permissions?.delete, currentUser.roles)}
                />
              </>
            ) : (
              <DynamicForm
                metadata={selectedEntity}
                endpoint={selectedEntity.route.replace('/', '')}
                editId={editId}
                onSave={handleSave}
                onCancel={handleCancel}
              />
            )}
          </>
        )}
      </div>
      </div>
    </div>
  );
}

const demoUsers = [
  { name: 'Admin', roles: ['User', 'Admin'] },
  { name: 'Manager', roles: ['User', 'Manager'] },
  { name: 'User', roles: ['User'] },
];

function allowed(roles: string[] | undefined, userRoles: string[]): boolean {
  if (!roles || roles.length === 0 || roles.includes('*')) return true;
  const have = userRoles.map(role => role.toLowerCase());
  return roles.some(role => have.includes(role.toLowerCase()));
}

const outsidePackages = [
  { name: 'Chd.AutoUI', usedHere: true, lineColor: '#1b7a43', line: 'You write the screen in C# and import one React package.', href: 'https://www.nuget.org/packages/Chd.AutoUI' },
  { name: 'Chd.Mapping.Roslyn', usedHere: true, lineColor: '#1b7a43', line: 'Maps two objects. Expressions the compiler can reject become implicit operators, so you assign one object to the other directly.', href: 'https://www.nuget.org/packages/Chd.Mapping.Roslyn' },
  { name: 'Chd.Logging', usedHere: true, lineColor: '#1b7a43', line: 'A compile-time aspect logs the call to Graylog and to a file. You add one attribute, and the call does not give up speed.', href: 'https://www.nuget.org/packages/Chd.Logging' },
  { name: 'Chd.Caching', usedHere: true, lineColor: '#1b7a43', line: 'One attribute caches the method in Redis. The next call returns the stored result, and a hit stays fast.', href: 'https://www.nuget.org/packages/Chd.Caching' },
  { name: 'Chd.Migrations', usedHere: true, lineColor: '#1b7a43', line: 'You version the schema in C# with Up and Down. The same migration runs on PostgreSQL, SQL Server, Oracle, and SQLite.', href: 'https://www.nuget.org/packages/Chd.Migrations' },
  { name: 'Chd.Workflow', line: 'You draw the flow, start an instance, and approve the waiting step. The definition and the running instance stay in the database.', href: 'https://www.nuget.org/packages/Chd.Workflow' },
  { name: 'Chd.Min.IO', line: 'A helper library that transfers your files quickly over the Amazon S3 protocol.', href: 'https://www.nuget.org/packages/Chd.Min.IO' },
];

function menuLabel(title: string): string {
  const text = (title || '').trim();
  if (!text) return text;
  return text.charAt(0).toUpperCase() + text.slice(1);
}

export default App;
