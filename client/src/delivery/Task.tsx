import { useState } from 'react'
import type { BoardData, Item, Submit } from './api'

type Props = { item: Item; index: number; state: BoardData; locked: boolean; submit: Submit; provider: string }

export function Task({ item, index, state, locked, submit, provider }: Props) {
  const [target, select] = useState('')
  const [environment, setEnvironment] = useState('')
  const [note, setNote] = useState('')
  const [pull, setPull] = useState(item.pullNumber?.toString() || '')
  const deps = item.dependencies.map(id => state.board.items.find(t => t.id === id))
  const ready = deps.every(d => d?.state === 'Accepted')
  const review = (action: string) => submit('review', { itemId: item.id, action, note })
  const inspect = (ai: boolean) => submit('inspect', {
    itemId: item.id, pullNumber: pull ? Number(pull) : undefined, reviewer: ai ? provider : undefined
  })
  const draft = item.state === 'Draft'
  const result = ['Review','Blocked'].includes(item.state)
  const cloud = target.endsWith('-cloud')
  return <details className="task" open={draft || result || ['Running','Remote','Queued'].includes(item.state)}>
    <summary><span className="number">{String(index+1).padStart(2,'0')}</span>{item.title}<span className="badge">{item.state}</span></summary>
    <p>{item.scope}</p><strong>Acceptance check</strong><p>{item.acceptance}</p>
    {deps.length > 0 && <p>Requires {deps.map(t => t?.title).join(', ')} · {ready ? 'Ready' : 'Waiting'}</p>}
    {item.target && <p className="path">{item.target} {item.branch} {item.baseRevision?.slice(0,10)}<br/>{item.worktree}</p>}
    {item.remoteId && <p className="path">{item.target === 'copilot-cloud' ?
      <a href={'https://github.com/copilot/tasks/' + encodeURIComponent(item.remoteId)} target="_blank" rel="noreferrer">Open cloud session</a> : 'Cloud task · ' + item.remoteId}</p>}
    {item.result && <pre>{item.result}</pre>}
    {item.evidence && <details><summary>Review evidence</summary><pre>{item.evidence}</pre></details>}
    {draft && ready && <>
      <label>Execution
        <select value={target} onChange={e => select(e.target.value)}>
          <option value="">Choose a worker</option>
          {!state.project.localOnly && <option value="copilot-cloud">GitHub Copilot Cloud</option>}
          {!state.project.localOnly && <option value="codex-cloud">Codex Cloud · Personal</option>}
          {state.project.localPath && <>
            <option value="manual">Prepare local worktree only</option>
            <option value="copilot">Copilot · Local worktree</option>
            <option value="codex">Codex · Local worktree</option>
          </>}
        </select>
      </label>
      {target === 'codex-cloud' && <label>Codex environment ID<input value={environment} onChange={e => setEnvironment(e.target.value)} placeholder="Verify the environment matches this repository"/></label>}
      {target && <>
        <p className="small">{cloud ? 'Send this task, goal and saved decisions to the selected cloud provider. It may create a branch and draft PR.' :
          target === 'manual' ? 'Create a local branch and worktree without an agent call.' : 'Run the selected agent in a new worktree from the current commit. Only approve trusted repositories.'}</p>
        <button className="primary" disabled={locked || (target === 'codex-cloud' && !environment.trim())}
          onClick={() => submit('approve',{ itemId: item.id, target, environment: target === 'codex-cloud' ? environment.trim() : undefined })}>Approve and queue</button>
      </>}
    </>}
    {result && <>
      {!state.project.localOnly && <label>GitHub pull request number<input type="number" min="1" value={pull} onChange={e => setPull(e.target.value)}/></label>}
      <div className="actions wrap">
        {item.pullNumber && <a href={'https://github.com/' + state.project.repository + '/pull/' + item.pullNumber} target="_blank" rel="noreferrer">Open PR</a>}
        {(item.worktree || pull || (item.target === 'codex-cloud' && item.remoteId)) &&
          <button disabled={locked} onClick={() => inspect(false)}>Refresh evidence</button>}
        {(item.worktree || pull) && <button disabled={locked || !provider} onClick={() => inspect(true)}>Review with {provider || 'agent'}</button>}
        {item.state === 'Review' && <button className="primary" disabled={locked} onClick={() => review('accept')}>Accept result</button>}
      </div>
      <p className="small">Acceptance records your review. Merge or integrate changes separately.</p>
    </>}
    {(draft || result) && <details><summary>Request a revision</summary>
      <label>Correction<input maxLength={2000} value={note} onChange={e => setNote(e.target.value)}/></label>
      <button disabled={locked || !note.trim()} onClick={() => review('revise')}>Create revised draft</button>
    </details>}
    {(draft || result || item.state === 'Queued') && <button className="subtle" disabled={locked}
      onClick={() => { if (confirm('Cancel this task? Any existing worktree and remote work will remain.')) void review('cancel') }}>Cancel task</button>}
  </details>
}
