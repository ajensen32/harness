import { ToolPicker } from '../delivery/ToolPicker'
import type { Summary } from '../overview/Overview'
import { useState } from 'react'
import { RefreshCw } from 'lucide-react'
import { api, useInventory } from '../delivery/api'

export function Runtime({ projectId, projects = [] }: { projectId: string; projects?: Summary[] }) {
  const [selected, choose] = useState(projectId)
  const target = projects.find((p) => p.id === selected) ?? projects[0]
  const [signing, sign] = useState(false)
  async function login() {
    sign(true)
    setStatus('Finish the GitHub sign-in in your browser…')
    try {
      await api('signin', { interactive: true })
      setStatus('Refreshing account…')
      reload()
    } catch (e) {
      setStatus((e as Error).message)
    } finally {
      sign(false)
    }
  }
  const [status, setStatus] = useState('Unchecked')
  const { data, error, reload } = useInventory(projectId)
  async function check() {
    setStatus('Checking…')
    try {
      const response = await fetch('/api/runtime/copilot/check', { method: 'POST' })
      setStatus(response.ok ? 'Local runtime responded' : 'Unavailable or busy. Try again.')
    } catch {
      setStatus('Could not reach the host.')
    }
  }
  return (
    <>
      <div className="row heading">
        <h1>Settings</h1>
        <button onClick={reload}>
          <RefreshCw />
          Refresh
        </button>
      </div>
      <section className="panel">
        <div className="kicker">GitHub Copilot · SDK v2</div>
        <h2>{data?.login || 'Account & runtime'}</h2>
        {error && <p role="alert">{error}</p>}
        {!data && !error && (
          <div className="loading-panel" role="status">
            Discovering local integrations…
          </div>
        )}
        {data && (
          <>
            <p>
              {data.native ? 'Desktop host' : 'Container · desktop login unavailable'} ·{' '}
              {data.copilot ? 'Signed in' : 'Sign-in needed'}
            </p>
            {data.notice && <p>{data.notice}</p>}
            <p>To connect or switch accounts, run the Copilot login command on this computer and refresh.</p>
            {data.native && (
              <button className="primary" onClick={login} disabled={signing}>
                {signing ? 'Waiting for GitHub…' : 'Sign in with GitHub'}
              </button>
            )}
            <details>
              <summary>Terminal sign-in</summary>
              <pre>copilot login</pre>
            </details>
            <div className="row">
              <span role="status" aria-label="Runtime check">
                {status}
              </span>
              <button onClick={check}>Check runtime</button>
            </div>
            <p className="small">
              The check verifies transport only. GitHub checks cloud eligibility when a task is submitted.
            </p>
            {(
              [
                ['Models', data.models.map((m) => m.name + ' · ' + m.id + (m.vision ? ' · vision' : ''))],
                ['MCP servers', data.servers],
                ['Tools', data.tools],
                ['Skills', data.skills],
                ['Plugins', data.plugins]
              ] as const
            ).map(([name, items]) => (
              <details key={name}>
                <summary>
                  {name} · {items.length}
                </summary>
                {!items.length && <p>None reported by this runtime.</p>}
                <ul>
                  {items.map((t, i) => (
                    <li key={i}>{t}</li>
                  ))}
                </ul>
              </details>
            ))}
            <p className="small">
              Only the selected project’s approved work specification goes to the cloud worker. Desktop
              connectors and credentials stay local.
            </p>
          </>
        )}
      </section>
      {target && (data || error) && (
        <section className="panel runtime-tools">
          <label>
            Project tools and MCP connections
            <select value={target.id} onChange={(e) => choose(e.target.value)}>
              {projects.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name} · {p.account || 'Unbound'}
                </option>
              ))}
            </select>
          </label>
          <ToolPicker key={target.id} projectId={target.id} account={target.account || data?.login || ''} />
        </section>
      )}
    </>
  )
}
