import { useState } from 'react'
import { Dialog } from '../Dialog'

export function Runtime({ close }: { close: () => void }) {
  const [status, setStatus] = useState('Unchecked')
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
    <p>Check the local runtime without signing in, calling a model or starting a cloud task.</p>
    <div className="row"><span role="status">{status}</span>
      <button className="primary" disabled={status === 'Checking…'} onClick={check}>Check runtime</button>
    </div>
  </Dialog>
}
