export const roles = ['Employee', 'ITSecurity', 'DeptManager', 'Finance', 'GeneralManager'] as const

export type Role = (typeof roles)[number]

export type PurchaseRequest = {
  id: number
  title: string
  description: string
  amount: number
  department: string
  category: string
  isUrgent: boolean
  isInternational: boolean
  isRevision: boolean
  revisionCount: number
  status: string
  createdBy: string
  createdAt: string
  updatedAt: string
  actions: string[]
}

export type HistoryEntry = {
  id: number
  actorName: string
  actorRole: string
  action: string
  fromStatus: string
  toStatus: string
  note: string
  createdAt: string
}

export type FlowNode = {
  id: string
  title: string
  current: boolean
  visited: boolean
  next: FlowNode[]
}

export type RequestDetail = {
  request: PurchaseRequest
  history: HistoryEntry[]
  flow: FlowNode | null
}

export type SaveRequest = {
  title: string
  description: string
  amount: number
  department: string
  category: string
  isUrgent: boolean
  isInternational: boolean
}
