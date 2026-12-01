import { PurchaseRequest, RequestDetail, Role, SaveRequest } from './types'

let role: Role = 'Employee'

export function setApiRole(next: Role) {
  role = next
}

async function call<T>(url: string, method: string, body?: unknown): Promise<T> {
  const response = await fetch(url, {
    method,
    headers: {
      'X-Role': role,
      ...(body ? { 'Content-Type': 'application/json' } : {})
    },
    body: body ? JSON.stringify(body) : undefined
  })
  if (!response.ok) throw new Error(url)
  return response.json()
}

export const purchasingApi = {
  requests: () => call<PurchaseRequest[]>('/api/requests', 'GET'),
  inbox: () => call<PurchaseRequest[]>('/api/inbox', 'GET'),
  detail: (id: number) => call<RequestDetail>(`/api/requests/${id}`, 'GET'),
  create: (input: SaveRequest) => call<PurchaseRequest>('/api/requests', 'POST', input),
  update: (id: number, input: SaveRequest) => call<PurchaseRequest>(`/api/requests/${id}`, 'PUT', input),
  submit: (id: number) => call<PurchaseRequest>(`/api/requests/${id}/submit`, 'POST'),
  approve: (id: number, note: string) => call<PurchaseRequest>(`/api/requests/${id}/approve`, 'POST', { note }),
  reject: (id: number, note: string) => call<PurchaseRequest>(`/api/requests/${id}/reject`, 'POST', { note }),
  revise: (id: number, note: string) => call<PurchaseRequest>(`/api/requests/${id}/revise`, 'POST', { note })
}
