/// <reference types="vite/client" />

declare module 'qp-workflow-react' {
  export function TreeDesigner(props: {
    apiUrl: string
    initialDefinitionId?: string
    headers?: Record<string, string>
    locale?: string
  }): JSX.Element

  export function WorkflowRunner(props: {
    apiUrl: string
    headers?: Record<string, string>
    instanceId: string
    theme?: 'dark' | 'light'
    onCompleted?: () => void
    onTransition?: () => void
  }): JSX.Element

  export function WorkflowInbox(props: {
    apiUrl: string
    headers?: Record<string, string>
    theme?: 'dark' | 'light'
    selectedId?: string
    definitionId?: string
    refreshToken?: number
    onSelect?: (row: { id: string }) => void
  }): JSX.Element

  export class WorkflowClient {
    constructor(options: { apiUrl: string; headers?: Record<string, string> })
    getInstances(filters?: { definitionId?: string; status?: string }): Promise<{ id: string; updatedAt?: string; createdAt: string }[]>
    getState(instanceId: string): Promise<{
      instance?: { data?: Record<string, unknown> }
      currentNode?: { title?: string; name?: string }
      availableActions: { action: string; label?: string }[]
    }>
    transition(instanceId: string, action: string, data?: Record<string, unknown>): Promise<unknown>
  }
}
