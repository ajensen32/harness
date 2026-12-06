import { useCallback, useEffect, useRef, useState } from 'react'
import { api } from './api'

export type Tool = {
  id: string
  name: string
  group: string
  source: string
  status: string
  authenticated: boolean
  eligible: boolean
  enabled: boolean
  reason?: string
  description?: string
  parameters?: string
  endpoint?: string
  transport?: string
}
type Catalog = { account?: string; tools: Tool[]; notice?: string; usage?: Record<string, string> }
export type Server = { name: string; url: string }
type Test = {
  status: string
  authentication?: string
  detail?: string
  at?: string
  tools?: { name: string; description?: string; readOnly: boolean }[]
}
export type ToolSelection = {
  enabledTools: string[]
  autoAllowEligibleReads: boolean
  servers?: Server[]
  inherited?: boolean
  preferredModel?: string
  reviewModel?: string
}
const lastChecks = new Map<string, Test>()

export function useToolCatalog(projectId: string, account: string) {
  const [catalog, setCatalog] = useState<Catalog>()
  const [selection, setSelection] = useState<ToolSelection>({
    enabledTools: [],
    autoAllowEligibleReads: true
  })
  const [test, setTest] = useState<Record<string, Test>>({})
  const [loading, setLoading] = useState(!!projectId && !!account)
  const [error, setError] = useState('')
  const pending = useRef<AbortController | null>(null)
  const cacheKey = account + '/' + projectId + '/'
  const refresh = useCallback(async () => {
    if (!projectId || !account) return
    pending.current?.abort()
    const ctrl = new AbortController()
    pending.current = ctrl
    setLoading(true)
    setError('')
    try {
      const query = '?' + new URLSearchParams({ projectId, account })
      const [next, prefs] = await Promise.all([
        api<Catalog>('tools' + query, undefined, ctrl.signal),
        api<ToolSelection>('tools/preferences' + query, undefined, ctrl.signal)
      ])
      if (ctrl.signal.aborted) return
      setCatalog(next)
      setTest(
        Object.fromEntries(
          next.tools
            .filter((t) => lastChecks.has(cacheKey + t.id))
            .map((t) => [t.id, lastChecks.get(cacheKey + t.id)!])
        )
      )
      setSelection({
        ...prefs,
        enabledTools: prefs.enabledTools ?? [],
        autoAllowEligibleReads: prefs.autoAllowEligibleReads ?? true
      })
    } catch (e) {
      if (!ctrl.signal.aborted) setError((e as Error).message)
    } finally {
      if (!ctrl.signal.aborted) setLoading(false)
    }
  }, [projectId, account, cacheKey])
  useEffect(() => {
    void refresh()
    return () => pending.current?.abort()
  }, [refresh])
  function forget(id: string) {
    lastChecks.delete(cacheKey + id)
    setTest((previous) => {
      const next = { ...previous }
      delete next[id]
      return next
    })
  }
  async function check(id: string, login = false) {
    setTest((v) => ({ ...v, [id]: { status: login ? 'Waiting for sign-in…' : 'Checking…' } }))
    let result: Test
    try {
      result = await api<Test>('tools/test', { projectId, account, toolId: id, login })
    } catch (e) {
      result = { status: 'Check failed', detail: (e as Error).message }
    }
    result.at = new Date().toLocaleString()
    lastChecks.set(cacheKey + id, result)
    setTest((v) => ({ ...v, [id]: result }))
  }

  return { catalog, selection, setSelection, test, check, forget, refresh, loading, error, setError }
}
