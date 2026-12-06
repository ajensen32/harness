import { CaptureButtons, ScreenshotView } from './Screenshots'
import { Markdown } from './Markdown'
import { useState } from 'react'
import type { BoardData, Item, Submit } from './api'

type Props = {
  item: Item
  index: number
  state: BoardData
  locked: boolean
  submit: Submit
  model: string
  account: string
}

export function Task({ item, index, state, locked, submit, model, account }: Props) {
  const [note, setNote] = useState('')
  const [minutes, setMinutes] = useState('')
  const [cloud, setCloud] = useState('')
  const [identity, setIdentity] = useState('')
  const repo = item.repository || state.project.repository
  const draft = item.state === 'Draft'
  const deps = item.dependencies.map((id) => state.board.items.find((t) => t.id === id))
  const ready = deps.every((t) => t?.state === 'Accepted' && t.integrated)
  const stale = state.board.revision !== item.revision
  const login = account || identity
  const selected = cloud || model
  const review = (action: string) =>
    submit('review', { itemId: item.id, action, note, minutes: minutes === '' ? null : Number(minutes) })
  return (
    <details className="task" open={!['Cancelled', 'Superseded', 'Accepted'].includes(item.state)}>
      <summary>
        <span className="number">{String(index + 1).padStart(2, '0')}</span>
        {item.title}
        <span className="badge">{item.state}</span>
      </summary>
      <p className="path">
        {repo} · revision {item.revision} {item.model} {item.baseRevision?.slice(0, 10)}
      </p>
      <Markdown text={item.scope} />
      {item.files?.length > 0 && (
        <>
          <strong>Approved file scope</strong>
          <pre>{item.files.join('\n')}</pre>
        </>
      )}
      {item.exclusions && <p>Excludes {item.exclusions}</p>}
      <strong>Acceptance check</strong>
      <Markdown text={item.acceptance} />
      {deps.length > 0 && (
        <p>
          Requires {deps.map((t) => t?.title).join(', ')} ·{' '}
          {ready ? 'Integrated' : 'Waiting for acceptance and integration'}
        </p>
      )}
      {item.remoteId && item.state === 'Blocked' && (
        <button disabled={locked} onClick={() => submit('inspect', { itemId: item.id })}>
          Reconnect to existing task
        </button>
      )}
      {item.remoteId && (
        <a
          href={'https://github.com/' + repo + '/copilot/tasks/' + encodeURIComponent(item.remoteId)}
          target="_blank"
          rel="noreferrer"
        >
          Open cloud task
        </a>
      )}
      {item.pullNumber && (
        <a href={'https://github.com/' + repo + '/pull/' + item.pullNumber} target="_blank" rel="noreferrer">
          Pull request #{item.pullNumber}
        </a>
      )}
      {item.result && <p>{item.result}</p>}
      {item.evidence && (
        <details>
          <summary>Verification evidence</summary>
          <pre>{item.evidence}</pre>
        </details>
      )}
      {item.head &&
        item.pullNumber &&
        ['Review', 'Accepted'].includes(item.state) &&
        item.files
          ?.filter((path) => /\.html$/i.test(path))
          .map((file) => (
            <div key={file}>
              <strong>Standalone HTML preview</strong>
              <p className="small">
                Render the selected file offline at the reviewed commit. External files and network access are
                blocked.
              </p>
              <CaptureButtons {...{ file, submit, locked }} head={item.head} itemId={item.id} />
            </div>
          ))}
      {state.board.history.map(
        (m) =>
          m.screenshot?.itemId === item.id && (
            <ScreenshotView key={m.screenshot.id} projectId={state.project.id} image={m.screenshot} />
          )
      )}
      {item.review && (
        <>
          <strong>Independent review</strong>
          <Markdown text={item.review} />
        </>
      )}
      {stale && <p>This task uses an older decision revision.</p>}
      {draft && ready && !stale && (
        <>
          {!account && (
            <label>
              GitHub login
              <input value={identity} onChange={(e) => setIdentity(e.target.value)} />
            </label>
          )}
          <label>
            Cloud model
            <select value={selected} onChange={(e) => setCloud(e.target.value)}>
              <option value={model}>{model || 'Choose a model'}</option>
              {['claude-haiku-4.5', 'claude-sonnet-4.6', 'claude-sonnet-4.5']
                .filter((m) => m !== model)
                .map((m) => (
                  <option key={m}>{m}</option>
                ))}
            </select>
          </label>
          <p className="small">
            GitHub checks model access on submission. Approval authorizes one paid task and a draft PR on the
            default branch of {repo} as {login || 'your account'}. No merge.
          </p>
          {!item.files?.length && <p>Provide the proposed files in a new draft before approval.</p>}
          <button
            className="primary"
            disabled={locked || !selected || !login || !item.files?.length || state.board.context?.paused}
            onClick={() => {
              if (confirm('Authorize one cloud task and draft PR in ' + repo + ' with ' + selected + '?'))
                void submit('approve', { itemId: item.id, model: selected, account: login })
            }}
          >
            Approve and queue
          </button>
        </>
      )}
      {item.pullNumber && !stale && (
        <div className="actions wrap">
          <button disabled={locked} onClick={() => submit('inspect', { itemId: item.id })}>
            Refresh evidence
          </button>
          <button
            disabled={locked || !model}
            onClick={() => submit('inspect', { itemId: item.id, review: true, model })}
          >
            Independent review
          </button>
        </div>
      )}
      {['Accepted', 'Cancelled', 'Superseded'].includes(item.state) && (
        <div className="actions wrap">
          <label>
            Active human minutes ·{' '}
            {item.attentionMinutes == null ? 'unrecorded' : item.attentionMinutes + ' saved'}
            <input
              type="number"
              min="0"
              max="100000"
              value={minutes}
              onChange={(e) => setMinutes(e.target.value)}
              placeholder="Include planning and rework"
            />
          </label>
          <button
            disabled={locked || minutes === ''}
            onClick={async () => {
              if (await submit('attention', { itemId: item.id, minutes: Number(minutes) })) setMinutes('')
            }}
          >
            Save minutes
          </button>
        </div>
      )}
      {['Draft', 'Review', 'Blocked'].includes(item.state) && (
        <>
          <label>
            Active human minutes
            <input
              type="number"
              min="0"
              value={minutes}
              onChange={(e) => setMinutes(e.target.value)}
              placeholder="Including review and rework"
            />
          </label>
          {item.state === 'Review' && (
            <button
              className="primary"
              disabled={locked || !item.verified || stale}
              onClick={() => review('accept')}
            >
              Accept result
            </button>
          )}
          <details>
            <summary>Request a revision</summary>
            <label>
              Correction
              <input maxLength={2000} value={note} onChange={(e) => setNote(e.target.value)} />
            </label>
            <button disabled={locked || !note.trim()} onClick={() => review('revise')}>
              Create revised draft
            </button>
          </details>
        </>
      )}
      {['Draft', 'Review', 'Blocked', 'Queued'].includes(item.state) && (
        <button className="subtle" disabled={locked} onClick={() => review('cancel')}>
          Cancel local task
        </button>
      )}
    </details>
  )
}
