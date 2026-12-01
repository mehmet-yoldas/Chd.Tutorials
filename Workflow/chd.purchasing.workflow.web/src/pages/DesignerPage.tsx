import { TreeDesigner } from 'qp-workflow-react'
import { useRole } from '../role'

export function DesignerPage() {
  const { role } = useRole()
  if (role !== 'GeneralManager')
    return <p>The general manager designs this workflow.</p>

  return (
    <div className="designer">
      <TreeDesigner
        apiUrl="/api/workflow"
        initialDefinitionId="purchase-approval"
        headers={{
          'X-Workflow-User': 'Selim Arslan',
          'X-Workflow-Roles': 'GeneralManager'
        }}
      />
    </div>
  )
}
