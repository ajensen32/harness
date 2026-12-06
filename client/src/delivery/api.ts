import { useEffect, useState } from 'react'
import type { Project } from '../projects/api'

export type Item = {
  id: string; title: string; scope: string; acceptance: string; dependencies: string[]; state: string
  target?: string; branch?: string; worktree?: string; remoteId?: string; result?: string
  evidence?: string; pullNumber?: number; startedAt?: string; completedAt?: string; baseRevision?: string
}
export type BoardData = {
  project: Project; version: number
  board: {
    revision: number; items: Item[]; decisions: string[]
    history: {role: string; text: string; at: string}[]
    inbox: {reason: string; proposal: string; dismissed: boolean; sources?: string[]}[]
  }
}
export type Inventory = { native: boolean; codex: boolean; copilot: boolean; login?: string; skills: string[]; servers: string[]; plugins: string[] }
export type Submit = (action: string, payload: Record<string, unknown>) => Promise<boolean>

export async function api<T>(path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  const result = await fetch('/api/delivery/' + path, {
    method: body ? 'POST' : 'GET', signal, headers: body ? {'Content-Type':'application/json'} : {},
    body: body ? JSON.stringify(body) : undefined
  })
  if (!result.ok) {
    const problem = await result.json().catch(() => ({}))
    throw new Error(problem.title || 'The host did not complete this action.')
  }
  return result.json()
}

export function useInventory(projectId: string) {
  const [data, set] = useState<Inventory>()
  const [error, fail] = useState('')
  useEffect(() => {
    const ctrl = new AbortController()
    api<Inventory>('runtime' + (projectId ? '?projectId=' + encodeURIComponent(projectId) : ''), undefined, ctrl.signal)
      .then(set).catch(e => { if (!ctrl.signal.aborted) fail(e.message) })
    return () => ctrl.abort()
  }, [projectId])
  return { data, error }
}
