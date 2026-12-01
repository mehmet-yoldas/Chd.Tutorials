import { createContext, ReactNode, useContext, useState } from 'react'
import { setApiRole } from './api'
import { Role, roles } from './types'

const RoleContext = createContext<{ role: Role; setRole: (role: Role) => void }>({
  role: 'Employee',
  setRole: () => undefined
})

export function RoleProvider({ children }: { children: ReactNode }) {
  const [role, setRoleState] = useState<Role>('Employee')

  function setRole(next: Role) {
    setApiRole(next)
    setRoleState(next)
  }

  return <RoleContext.Provider value={{ role, setRole }}>{children}</RoleContext.Provider>
}

export function useRole() {
  return useContext(RoleContext)
}

export function RoleSelect() {
  const { role, setRole } = useRole()
  return (
    <label className="role">
      Role
      <select value={role} onChange={event => setRole(event.target.value as Role)}>
        {roles.map(item => <option key={item} value={item}>{item}</option>)}
      </select>
    </label>
  )
}
