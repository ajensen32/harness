import { useEffect, useState } from 'react'
import { ArrowUpRight, Check, RefreshCw } from 'lucide-react'
import { agentsApi, type AgentProject, type FindingRow } from './api'
import './agents.css'

export function ImproverInbox() {
  const [findings, setFindings] = useState<FindingRow[]>([])
  const [projects, setProjects] = useState<AgentProject[]>([])
  const [targets, setTargets] = useState<Record<string, string>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState('')
  const load = async (signal?: AbortSignal) => {
    const [f, p] = await Promise.all([
      agentsApi<FindingRow[]>('inbox', undefined, signal),
      agentsApi<AgentProject[]>('projects', undefined, signal)
    ])
    setFindings(f)
    setProjects(p)
    setTargets((old) => Object.fromEntries(f.map((row) => [row.finding.id, old[row.finding.id] || ''])))
  }
  useEffect(() => {
    const controller = new AbortController()
    void load(controller.signal).catch((e) => {
      if (!controller.signal.aborted) setError(e.message)
    })
    return () => controller.abort()
  }, [])
  useEffect(() => {
    const id = location.hash.split('/')[1]
    if (id) document.getElementById(id)?.scrollIntoView({ block: 'center' })
  }, [findings])
  const act = async (id: string, path: string, body: unknown) => {
    setBusy(id)
    setError('')
    try {
      await agentsApi(path, body)
      await load()
      window.dispatchEvent(new Event('harness-update'))
    } catch (e) {
      setError(e instanceof Error ? e.message : 'The host did not complete this action.')
    } finally {
      setBusy('')
    }
  }
  return (
    <section className="panel improver-inbox">
      <div className="row">
        <h2>Background review findings</h2>
        <button className="subtle" onClick={() => void load().catch((e) => setError(e.message))}>
          <RefreshCw /> Refresh
        </button>
      </div>
      <p>
        These findings come from separate workflow reviews. Review the evidence before creating a normal
        project request.
      </p>
      {error && <div role="alert">{error}</div>}
      {!findings.length && <p>No open background findings.</p>}
      {findings.map(({ projectId, projectName, requestTitle, runStatus, finding }) => (
        <article id={finding.id} key={finding.id}>
          <div className="row">
            <h3>{finding.title}</h3>
            <span className="badge">{runStatus}</span>
          </div>
          <small>
            {projectName} · {requestTitle}
          </small>
          <a className="event" href={'#Agents/' + finding.runId}>
            View review trace <ArrowUpRight />
          </a>
          <dl>
            <div>
              <dt>Expected</dt>
              <dd>{finding.expected}</dd>
            </div>
            <div>
              <dt>Observed</dt>
              <dd>{finding.observed}</dd>
            </div>
            <div>
              <dt>Impact and cause</dt>
              <dd>
                {finding.impact} {finding.likelyCause}
              </dd>
            </div>
            <div>
              <dt>Evidence</dt>
              <dd>{finding.evidenceIds.join(', ') || 'None linked'}</dd>
            </div>
            <div>
              <dt>Smallest proposed fix</dt>
              <dd>{finding.smallestFix}</dd>
            </div>
            <div>
              <dt>Reproduction and control</dt>
              <dd>
                {finding.reproduction} Successful control: {finding.successfulControl}
              </dd>
            </div>
            <div>
              <dt>Measure and rollback</dt>
              <dd>
                {finding.improvementMeasure} Rollback: {finding.rollback}
              </dd>
            </div>
            <div>
              <dt>Uncertainty</dt>
              <dd>{finding.uncertainty}</dd>
            </div>
          </dl>
          {finding.fixRequestId ? (
            <a className="event" href={'#' + finding.fixProjectId}>
              <span>Linked request created</span>
              <ArrowUpRight />
            </a>
          ) : (
            <div className="agent-apply">
              <label>
                Confirmed target project
                <select
                  value={targets[finding.id] || ''}
                  onChange={(e) => setTargets((t) => ({ ...t, [finding.id]: e.target.value }))}
                >
                  <option value="">Choose a project…</option>
                  {projects.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name}
                      {p.account ? ` · ${p.account}` : ''}
                    </option>
                  ))}
                </select>
              </label>
              <button
                className="primary"
                disabled={busy === finding.id || !targets[finding.id]}
                onClick={() =>
                  void act(finding.id, 'findings/apply', {
                    request: {
                      sourceProjectId: projectId,
                      findingId: finding.id,
                      targetProjectId: targets[finding.id],
                      account: projects.find((p) => p.id === targets[finding.id])?.account || ''
                    }
                  })
                }
              >
                <ArrowUpRight /> Apply fix as a request
              </button>
            </div>
          )}
          <button
            className="subtle"
            disabled={busy === finding.id}
            onClick={() => void act(finding.id, 'findings/dismiss', { projectId, findingId: finding.id })}
          >
            <Check /> Dismiss finding
          </button>
        </article>
      ))}
    </section>
  )
}
