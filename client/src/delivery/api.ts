import { useEffect, useState } from 'react'
import type { Project } from '../projects/api'

export type Item = {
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
  baseRevision?: string
}
export type Context = {
  name: string
  account: string
  knowledge: string
  repositories: { repository: string; role: string; folder: string }[]
  autonomy: string
  autoReview: boolean
  paused: boolean
  reuseAnswers?: boolean
  skills?: string[]
}
export type BoardData = {
  project: Project
  version: number
  board: {
    context?: Context
    questions: { id: string; text: string; answer?: string; recommendation?: string; automatic?: boolean }[]
    revision: number
    items: Item[]
    decisions: string[]
    history: { role: string; text: string; at: string }[]
    inbox: { reason: string; proposal: string; dismissed: boolean; sources?: string[] }[]
  }
}
export type Model = { id: string; name: string; vision: boolean; efforts: string[]; rate?: number }
export type Inventory = {
  native: boolean
  models: Model[]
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
