import { useEffect, useState } from 'react'
import type { Project } from '../projects/api'

export type WorkRequest = {
  id: string
  text: string
  model: string
  account: string
  status: string
  created: string
  missingInventory?: boolean
  expectedRequirements?: number
  summary?: string
  error?: string
  requirements: { id: string; text: string; source?: string }[]
  corrections?: string[]
  contextSources?: string[]
  completedAt?: string
}
export type DecisionPolicy = {
  technical: boolean
  business: boolean
  externalReads: boolean
  externalWrites: boolean
  database: string
  delivery: string
  security: boolean
  maxTasks: number
  maxCalls: number
  expiresAt?: string
}
export type Item = {
  requestId?: string
  requirementIds?: string[]
  previousId?: string
  approach?: string
  risks?: string
  rollback?: string
  changes?: string[]
  planVersion?: number
  proxyNote?: string
  stale?: boolean
  id: string
  title: string
  scope: string
  acceptance: string
  dependencies: string[]
  state: string
  target?: string
  repository?: string
  files: string[]
  exclusions: string
  account?: string
  model?: string
  revision: number
  attentionMinutes?: number
  verified: boolean
  integrated: boolean
  head?: string
  review?: string
  remoteId?: string
  result?: string
  evidence?: string
  pullNumber?: number
  startedAt?: string
  completedAt?: string
  contracts?: string
  validation?: string[]
  fileActions?: string[]
  sentBrief?: string
  proxyApproved?: boolean
  reviewDisposition?: string
  checkedAt?: string
  baseRevision?: string
}
export type Context = {
  name: string
  account: string
  knowledge: string
  repositories: { repository: string; role: string; folder: string }[]
  policy?: DecisionPolicy
  autonomy: string
  autoReview: boolean
  paused: boolean
  reuseAnswers?: boolean
  skills?: string[]
}
export type Question = {
  requestId?: string
  context?: string
  why?: string
  impact?: string
  category?: string
  proxyNote?: string
  deferred?: boolean
  clarifications?: string[]
  version?: number
  id: string
  text: string
  answer?: string
  recommendation?: string
  automatic?: boolean
  kind?: string
  options?: string[]
  allowOther?: boolean
}
export type BoardData = {
  project: Project
  version: number
  board: {
    context?: Context
    requests?: WorkRequest[]
    questions: Question[]
    revision: number
    items: Item[]
    decisions: string[]
    history: Message[]
    inbox: { reason: string; proposal: string; dismissed: boolean; sources?: string[] }[]
  }
}
export type Model = {
  id: string
  name: string
  vision: boolean
  efforts: string[]
  rate?: number
  vendor?: string
  restriction?: string
}
export type Inventory = {
  native: boolean
  models: Model[]
  catalog?: Model[]
  skillCards?: {
    name: string
    description: string
    source: string
    path?: string
    content?: string
    enabled: boolean
  }[]
  tools: string[]
  notice?: string
  copilot: boolean
  login?: string
  skills: string[]
  servers: string[]
  plugins: string[]
}
export type Submit = (action: string, payload: Record<string, unknown>) => Promise<boolean>

export async function api<T>(path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  const result = await fetch('/api/delivery/' + path, {
    method: body ? 'POST' : 'GET',
    signal,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined
  })
  if (!result.ok) {
    const problem = await result.json().catch(() => ({}))
    throw new Error(
      Object.values(problem.errors ?? {})
        .flat()
        .join(' ') ||
        problem.title ||
        'The host did not complete this action.'
    )
  }
  return result.json()
}

export function useInventory(projectId: string) {
  const [data, set] = useState<Inventory>()
  const [error, fail] = useState('')
  const [revision, refresh] = useState(0)
  useEffect(() => {
    fail('')
    set(undefined)
    const ctrl = new AbortController()
    api<Inventory>(
      'runtime' + (projectId ? '?projectId=' + encodeURIComponent(projectId) : ''),
      undefined,
      ctrl.signal
    )
      .then(set)
      .catch((e) => {
        if (!ctrl.signal.aborted) fail(e.message)
      })
    return () => ctrl.abort()
  }, [projectId, revision])
  return { data, error, reload: () => refresh((v) => v + 1) }
}

export type Step = { kind: string; text: string; at: string; callId?: string }
export type Screenshot = { id: string; mobile: boolean; source: string; itemId?: string; head?: string }
export const imageUrl = (projectId: string, id: string) =>
  '/api/delivery/screenshots/' + encodeURIComponent(projectId) + '/' + encodeURIComponent(id)
export type Message = {
  requestId?: string
  screenshot?: Screenshot
  captureUrl?: string
  questionIds?: string[]
  resumeMode?: string
  role: string
  text: string
  at: string
  steps?: Step[]
  model?: string
}
export type LiveTurn = { id?: string; messages: Message[]; steps: Step[]; answer: string; mode: string }

export async function streamChat(
  payload: unknown,
  signal: AbortSignal,
  update: (event: Step & { turnId?: string }) => void
) {
  const response = await fetch('/api/delivery/chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/x-ndjson' },
    signal,
    body: JSON.stringify(payload)
  })
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}))
    throw new Error(problem.title || 'Could not start this turn.')
  }
  if (!response.body) throw new Error('No response stream. Refresh before retrying.')
  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  try {
    while (true) {
      const chunk = await reader.read()
      if (chunk.done) break
      buffer += chunk.value
      const lines = buffer.split('\n')
      buffer = lines.pop() || ''
      for (const line of lines) {
        if (!line.trim()) continue
        const frame = JSON.parse(line)
        if (frame.kind === 'error') throw new Error(frame.text)
        if (frame.kind === 'done') return frame.state as BoardData
        update(frame)
      }
    }
    throw new Error('The connection closed before confirmation. Refresh before retrying.')
  } finally {
    reader.releaseLock()
  }
}
