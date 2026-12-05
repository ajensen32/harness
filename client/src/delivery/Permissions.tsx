import { useEffect, useState } from 'react'
import { api } from './api'

type Request = { id: string; provider: string; operation: string; expiresAt: string }

export function Permissions({ projectId }: { projectId: string }) {
  const [pending, set] = useState<Request[]>([])
  const [busy, working] = useState(false)
  const [problem, fail] = useState('')
  useEffect(() => {
    const ctrl = new AbortController()
    async function load() {
      try {
        const items = await api<Request[]>('permissions/' + projectId, undefined, ctrl.signal)
        if (!ctrl.signal.aborted) { set(items); fail('') }
      } catch {
        if (!ctrl.signal.aborted) fail('Could not check tool requests. Retrying…')
      }
    }
    void load()
    const timer = setInterval(load, 2000)
    return () => { ctrl.abort(); clearInterval(timer) }
  }, [projectId])
  const next = pending[0]
  async function answer(allow: boolean) {
    working(true)
    try {
      await api('permissions', { projectId, requestId: next.id, allow })
      set(items => items.filter(x => x.id !== next.id))
    } catch (e) { fail((e as Error).message) }
    finally { working(false) }
  }
  if (!next) return problem ? <p role="alert">{problem}</p> : null
  return <article role="alert" key={next.id}>
    <h3>Copilot needs permission · {next.provider === 'copilot-cloud' ? 'Cloud' : 'Local'}</h3>
    <p>Review this action before allowing it. The request expires at {new Date(next.expiresAt).toLocaleTimeString()}.</p>
    <pre dir="ltr">{next.operation}</pre>
    {problem && <p>{problem}</p>}
    <div className="actions">
      <button disabled={busy} onClick={() => answer(false)}>Deny</button>
      <button disabled={busy} onClick={() => answer(true)}>Allow once</button>
    </div>
  </article>
}
