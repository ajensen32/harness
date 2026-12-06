import { useCallback, useEffect, useRef, useState } from 'react'
import { Activity, CircleDot, Play, RefreshCw, RotateCcw, X } from 'lucide-react'
import { agentsApi, watchReviews, type ReviewPulse, type AgentProject, type RunRow } from './api'
import { RunDetails } from './RunDetails'
import './agents.css'

export function AgentsPage() {
  const [projects, setProjects] = useState<AgentProject[]>([])
  const [runs, setRuns] = useState<RunRow[]>([])
  const [projectId, setProjectId] = useState('')
  const [requestId, setRequestId] = useState('')
  const [error, setError] = useState('')
  const [streamError, setStreamError] = useState(false)
  const [loaded, setLoaded] = useState(false)
  const [live, setLive] = useState<ReviewPulse[]>([])
  const [focusRun, focus] = useState(location.hash.split('/')[1] || '')
  const [draft, setDraft] = useState<string>()
  const revision = useRef(0)
  const [busy, setBusy] = useState(false)
  const refresh = useCallback(async (signal?: AbortSignal) => {
    const ticket = ++revision.current
    const [p, r] = await Promise.all([
      agentsApi<AgentProject[]>('projects', undefined, signal),
      agentsApi<RunRow[]>('runs', undefined, signal)
    ])
    if (ticket !== revision.current || signal?.aborted) return
    setLoaded(true)
    setProjects(p)
    setRuns(r)
    setProjectId((old) => (p.some((x) => x.id === old) ? old : (p[0]?.id ?? '')))
  }, [])
  useEffect(() => {
    const controller = new AbortController()
    const load = () =>
      void refresh(controller.signal).catch((e) => {
        if (!controller.signal.aborted) setError(e.message)
      })
    setError('')
    load()
    let previous = ''
    const stop = watchReviews(
      (rows) => {
        setStreamError(false)
        setLive(rows)
        const ids = rows.map((r) => r.runId).join(',')
        if (ids !== previous) load()
        previous = ids
      },
      () => setStreamError(true)
    )
    const timer = setInterval(load, 10000)
    return () => {
      stop()
      controller.abort()
      clearInterval(timer)
    }
  }, [refresh])
  const arrived = runs.some((r) => r.run.id === focusRun)
  useEffect(() => {
    if (arrived && focusRun) document.getElementById(focusRun)?.scrollIntoView({ block: 'nearest' })
  }, [focusRun, arrived])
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
      const result = await agentsApi<{ runId?: string }>(path, body)
      if (result?.runId) focus(result.runId)
      if (path === 'settings') setDraft(undefined)
      await refresh()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'The host did not complete this action.')
    } finally {
      setBusy(false)
    }
  }
  if (!loaded && !error)
    return (
      <section className="panel loading-panel" role="status">
        Loading reviews…
      </section>
    )
  return (
    <div className="agents-page">
      <section className="panel">
        <div className="row">
          <h2>Improver</h2>
          <button className="subtle" onClick={() => void refresh().catch((e) => setError(e.message))}>
            <RefreshCw /> Refresh
          </button>
        </div>
        <p className="agent-intro">
          Check how Harness handled a request. Reviews leave the original work unchanged.
        </p>
        <div className="agent-controls">
          <label>
            Project
            <select
              value={projectId}
              onChange={(e) => {
                setProjectId(e.target.value)
                setRequestId('')
                setDraft(undefined)
              }}
            >
              {projects.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            Review a completed request
            <select
              value={requestId}
              onChange={(e) => setRequestId(e.target.value)}
              disabled={!selected?.requests.length}
            >
              {!selected?.requests.length && (
                <option value="">{selected ? 'No completed requests' : 'Select a project'}</option>
              )}
              {(selected?.requests || []).map((r) => (
                <option key={r.id} value={r.id}>
                  {r.title.slice(0, 90)} · {r.status}
                </option>
              ))}
            </select>
          </label>
          <button
            className="primary"
            disabled={
              !selected ||
              !requestId ||
              busy ||
              runs.some(
                (row) =>
                  row.run.sourceRequestId === requestId && ['Queued', 'Running'].includes(row.run.status)
              )
            }
            onClick={() => void mutate('runs', { projectId, requestId })}
          >
            <Play /> Run review
          </button>
        </div>
        <details className="review-preferences">
          <summary>
            Review settings · {selected?.model || 'No model'} · Automatic reviews{' '}
            {selected?.enabled ? 'on' : 'off'}
          </summary>
          <div className="agent-options">
            <label className="agent-check">
              <input
                type="checkbox"
                checked={selected?.enabled || false}
                disabled={!selected || busy}
                onChange={(e) =>
                  selected &&
                  void mutate('settings', { projectId, enabled: e.target.checked, model: selected.model })
                }
              />
              Review completed requests automatically
            </label>
            <div className="agent-model">
              <label htmlFor="review-model">Model</label>
              <input
                id="review-model"
                value={draft ?? selected?.model ?? 'claude-haiku-4.5'}
                disabled={!selected || busy}
                maxLength={100}
                onChange={(e) => setDraft(e.target.value)}
              />
              <button
                disabled={!selected || busy || !draft?.trim() || draft === selected.model}
                onClick={() =>
                  selected &&
                  void mutate('settings', { projectId, enabled: selected.enabled, model: draft?.trim() })
                }
              >
                Save model
              </button>
            </div>
          </div>
        </details>
        {selected && !selected.requests.length && (
          <p className="small">Complete or cancel a request in this project to review it.</p>
        )}
        {error && <div role="alert">{error}</div>}
        {!projects.length && <p>No projects are available for background reviews.</p>}
      </section>
      <section className="panel agent-runs">
        <h2>
          Runs <span className="count">{runs.length}</span>
        </h2>
        {streamError && <p role="status">Live updates disconnected. Reconnecting and checking saved runs…</p>}
        {!runs.length ? (
          <p>No reviews yet. Run one on a completed request or enable automatic reviews for a project.</p>
        ) : (
          runs.map(({ projectId: pid, projectName, requestTitle, run }) => (
            <article key={run.id} id={run.id} className="agent-run" aria-label={projectName + ' review'}>
              <div className="row">
                <div>
                  <small>{projectName}</small>
                  <strong>{requestTitle}</strong>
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
                {run.status === 'Findings' && (
                  <a href={'#Inbox/' + run.findingIds[0]}>
                    <CircleDot size={14} /> {run.findingIds.length} in Inbox
                  </a>
                )}
              </div>
              {run.failure && <p>{run.failure}</p>}
              <RunDetails run={run} pulse={live.find((p) => p.runId === run.id)} open={focusRun === run.id} />
            </article>
          ))
        )}
      </section>
    </div>
  )
}
