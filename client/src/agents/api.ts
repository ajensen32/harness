export type AgentRequest = {
  id: string
  title: string
  status: string
  created: string
  completedAt?: string
}
export type AgentProject = {
  id: string
  name: string
  account?: string
  enabled: boolean
  model: string
  requests: AgentRequest[]
}
export type ImproverEvent = { id: string; at: string; kind: string; summary: string }
export type ImproverReport = {
  expectedWorkflow: string
  observedBehavior: string
  impact: string
  likelyCause: string
  uncertainty: string
  smallestFix: string
  reproduction: string
  successfulControl: string
  improvementMeasure: string
  rollback: string
}
export type ImproverRun = {
  id: string
  trigger: string
  sourceRequestId: string
  sourceCompletedAt?: string
  parentRunId?: string
  model: string
  status: string
  queuedAt: string
  startedAt?: string
  completedAt?: string
  durationMs?: number
  inputSnapshot: string
  timeline: ImproverEvent[]
  report?: ImproverReport
  findingIds: string[]
  failure?: string
}
export type Finding = {
  id: string
  runId: string
  sourceRequestId: string
  title: string
  expected: string
  observed: string
  evidenceIds: string[]
  impact: string
  likelyCause: string
  uncertainty: string
  smallestFix: string
  target: string
  reproduction: string
  successfulControl: string
  improvementMeasure: string
  rollback: string
  createdAt: string
  dismissed: boolean
  fixProjectId?: string
  fixRequestId?: string
}
export type RunRow = { projectId: string; projectName: string; requestTitle: string; run: ImproverRun }
export type FindingRow = {
  projectId: string
  projectName: string
  requestTitle: string
  runStatus: string
  finding: Finding
}

export async function agentsApi<T>(path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  const response = await fetch('/api/agents/' + path, {
    method: body === undefined ? 'GET' : 'POST',
    signal,
    headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body)
  })
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}))
    throw new Error(
      problem.title ||
        Object.values(problem.errors ?? {})
          .flat()
          .join(' ') ||
        'The host did not complete this action.'
    )
  }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}
