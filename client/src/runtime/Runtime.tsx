import { useState } from 'react'
import { Dialog } from '../Dialog'
import { useInventory } from '../delivery/api'

export function Runtime({ close, projectId }: { close: () => void; projectId: string }) {
  const [status, setStatus] = useState('Unchecked')
  const { data, error } = useInventory(projectId)
  async function check() {
    setStatus('Checking…')
    try {
      const response = await fetch('/api/runtime/copilot/check', { method: 'POST' })
      if (!response.ok) throw new Error()
      setStatus('Local runtime responded')
    } catch {
      setStatus('Unavailable or busy. Try again.')
    }
  }
  return <Dialog title="Copilot SDK v2" close={close}>
    <p>Test local transport without calling a model or starting a cloud task.</p>
    <div className="row"><span role="status">{status}</span>
      <button className="primary" disabled={status === 'Checking…'} onClick={check}>Check runtime</button>
    </div>
    <h3>Host connections</h3>
    {error && <p role="alert">{error}</p>}
    {data ? <>
      <p>{data.native ? 'Native host' : 'Docker · host credentials unavailable'}<br/>
        GitHub Copilot · {data.copilot ? data.login || 'Signed in' : 'Sign-in unavailable'}<br/>
        Codex · {data.codex ? 'ChatGPT connected' : 'Sign-in unavailable'}</p>
      <p className="small">Discovered on this host. Provider policy controls which tools can run. Local tools do not travel to cloud workers.</p>
      {([['Skills',data.skills],['MCP servers',data.servers],['Plugin directories', data.plugins]] as const).map(([label, names]) =>
        <details key={label}><summary>{label} · {names.length}</summary><ul>{names.map(name => <li key={name}>{name}</li>)}</ul></details>)}
    </> : !error && <p>Checking sign-in and local tools…</p>}
  </Dialog>
}
