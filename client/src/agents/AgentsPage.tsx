import { useCallback, useEffect, useState } from 'react'
import { Activity, CircleCheck, CircleDot, Play, RefreshCw, RotateCcw, X } from 'lucide-react'
import { agentsApi, type AgentProject, type RunRow } from './api'
import { RunDetails } from './RunDetails'
import './agents.css'

export function AgentsPage() {
  const [projects, setProjects] = useState<AgentProject[]>([])
  const [runs, setRuns] = useState<RunRow[]>([])
  const [projectId, setProjectId] = useState('')
  const [requestId, setRequestId] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const refresh = useCallback(
    async (signal?: AbortSignal) => {
      const [p, r] = await Promise.all([
        agentsApi<AgentProject[]>('projects', undefined, signal),
        agentsApi<RunRow[]>('runs', undefined, signal)
      ])
      setProjects(p)
      setRuns(r)
      if (!projectId && p.length) setProjectId(p[0].id)
    },
    [projectId]
  )
  useEffect(() => {
    const controller = new AbortController()
    const load = () =>
      void refresh(controller.signal).catch((e) => {
        if (!controller.signal.aborted) setError(e.message)
      })
    setError('')
    load()
    const timer = setInterval(load, 8000)
    return () => {
      controller.abort()
      clearInterval(timer)
    }
  }, [refresh])
  const selected = projects.find((p) => p.id === projectId)
  useEffect(() => {
    setRequestId((old) =>
      selected?.requests.some((r) => r.id === old) ? old : selected?.requests[0]?.id || ''
    )
  }, [projectId, selected?.requests])
  const mutate = async (path: string, body: unknown) => {
    setBusy(true)
    setError('')
    try {
      await agentsApi(path, body)
      await refresh()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'The host did not complete this action.')
    } finally {
      setBusy(false)
    }
  }
  return (
    <div className="agents-page">
      <section className="panel">
        <div className="row">
          <h2>Improver</h2>
          <button className="subtle" onClick={() => void refresh().catch((e) => setError(e.message))}>
            <RefreshCw /> Refresh
          </button>
        </div>
        <p>
          Reviews run separately from delivery and cannot change its result. Automatic reviews start only for
          projects where the Improver is enabled.
        </p>
        <div className="agent-controls">
          <label>
            Project
            <select value={projectId} onChange={(e) => setProjectId(e.target.value)}>
              {projects.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </select>
          </label>
          <label className="agent-check">
            <input
              type="checkbox"
              checked={selected?.enabled || false}
              disabled={!selected || busy}
              onChange={(e) =>
                selected &&
                void mutate('settings', {
                  projectId,
                  enabled: e.target.checked,
                  model: selected.model || 'claude-haiku-4.5'
                })
              }
            />
            Review completed requests automatically
          </label>
          <label>
            Model
            <input
              value={selected?.model || 'claude-haiku-4.5'}
              disabled={!selected || busy}
              maxLength={100}
              onChange={(e) =>
                setProjects((rows) =>
                  rows.map((p) => (p.id === projectId ? { ...p, model: e.target.value } : p))
                )
              }
            />
            <button
              disabled={!selected || busy || !selected.model}
              onClick={() =>
                selected &&
                void mutate('settings', { projectId, enabled: selected.enabled, model: selected.model })
              }
            >
              Save model
            </button>
          </label>
          <label>
            Review a completed request
            <select
              value={requestId}
              onChange={(e) => setRequestId(e.target.value)}
              disabled={!selected?.requests.length}
            >
              {(selected?.requests || []).map((r) => (
                <option key={r.id} value={r.id}>
                  {r.title.slice(0, 90)} · {r.status}
                </option>
              ))}
            </select>
          </label>
          <button
            className="primary"
            disabled={!selected || !requestId || busy}
            onClick={() => void mutate('runs', { projectId, requestId })}
          >
            <Play /> Run review
          </button>
        </div>
        {error && <div role="alert">{error}</div>}
        {!projects.length && <p>No projects are available for background reviews.</p>}
      </section>
      <section className="panel agent-runs">
        <h2>Runs</h2>
        {!runs.length ? (
          <p>No reviews yet. Run one on a completed request or enable automatic reviews for a project.</p>
        ) : (
          runs.map(({ projectId: pid, projectName, requestTitle, run }) => (
            <article key={run.id} id={run.id} className="agent-run">
              <div className="row">
                <div>
                  <strong>{projectName}</strong>
                  <small>{requestTitle}</small>
                </div>
                <span className={'badge run-' + run.status.toLowerCase().replaceAll(' ', '-')}>
                  {run.status}
                </span>
              </div>
              <div className="agent-meta">
                <span>
                  <Activity size={14} /> {run.trigger} · {run.model}
                </span>
                <time>{new Date(run.queuedAt).toLocaleString()}</time>
                {run.durationMs != null && <span>{(run.durationMs / 1000).toFixed(1)} s</span>}
                {['Queued', 'Running'].includes(run.status) && (
                  <button onClick={() => void mutate('runs/cancel', { projectId: pid, runId: run.id })}>
                    <X /> Cancel
                  </button>
                )}
                {['Failed', 'Cancelled'].includes(run.status) && (
                  <button onClick={() => void mutate('runs/retry', { projectId: pid, runId: run.id })}>
                    <RotateCcw /> Retry
                  </button>
                )}
                {run.status === 'No findings' && (
                  <span>
                    <CircleCheck size={14} /> Clean review
                  </span>
                )}
                {run.status === 'Findings' && (
                  <a href={'#Inbox/' + run.findingIds[0]}>
                    <CircleDot size={14} /> {run.findingIds.length} in Inbox
                  </a>
                )}
              </div>
              {run.failure && <p>{run.failure}</p>}
              <RunDetails run={run} open={decodeURIComponent(location.hash.split('/')[1] || '') === run.id} />
            </article>
          ))
        )}
      </section>
    </div>
  )
}
