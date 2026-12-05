import { useState, type FormEvent } from 'react'
import { Dialog } from '../Dialog'
import { registerProject, type Project } from './api'

export function Register({ close, saved }: { close: () => void; saved: (project: Project) => void }) {
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState('')
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    setProblem('')
    try {
      saved(await registerProject(String(form.get('repository')).trim(), String(form.get('goal')).trim()))
    } catch (error) {
      setProblem(error instanceof Error ? error.message : 'Unable to save this project.')
      setBusy(false)
    }
  }
  return <Dialog title="Add project" close={close}>
    <p>Save a project brief on this computer. GitHub access is separate.</p>
    <form onSubmit={submit}>
      <label>GitHub repository<input name="repository" placeholder="owner/repository" required maxLength={140}/></label>
      <label>Project goal<textarea name="goal" placeholder="What should this project accomplish?" required maxLength={1000}/></label>
      {problem && <p role="alert">{problem}</p>}
      <div className="actions">
        <button type="button" onClick={close}>Cancel</button>
        <button className="primary" disabled={busy}>{busy ? 'Saving…' : 'Save project'}</button>
      </div>
    </form>
  </Dialog>
}
