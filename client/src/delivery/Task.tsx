import { useTaskTime } from './useTaskTime'
import { ReviewEvidence } from './ReviewEvidence'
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
  reviewModel?: string
  model: string
  account: string
  onInspect?: (id: string) => void
}

export function Task({ item, index, state, locked, submit, model, reviewModel, account, onInspect }: Props) {
  const [note, setNote] = useState('')
  const { record, estimate } = useTaskTime(state.project.id + item.id)
  const [minutes, setMinutes] = useState('')
  const [cloud, setCloud] = useState('')
  const [identity, setIdentity] = useState('')
  const repo = item.repository || state.project.repository
  const draft = item.state === 'Draft'
  const deps = item.dependencies.map((id) => state.board.items.find((t) => t.id === id))
  const ready =
    (!item.requestId || state.board.requests?.find((r) => r.id === item.requestId)?.status === 'Delivery') &&
    deps.every((t) => t?.state === 'Accepted' && t.integrated)
  const stale = item.stale || state.board.revision !== item.revision
  const login = account || identity
  const selected = cloud || model
  const review = (action: string) =>
    item.requestId && action === 'revise'
      ? submit('amend', { itemId: item.id, note })
      : submit('review', {
          itemId: item.id,
          action,
          note,
          minutes: minutes === '' ? estimate : Number(minutes)
        })
  return (
    <details
      className="task"
      onPointerMove={record}
      onKeyDown={record}
      onPointerDown={record}
      onWheel={record}
      open={!['Cancelled', 'Superseded', 'Accepted'].includes(item.state)}
    >
      <summary>
        <span className="number">{String(index + 1).padStart(2, '0')}</span>
        {item.title}
        <span className="badge" data-state={item.state}>
          {item.state}
        </span>
      </summary>
      <p className="path">
        {repo} · Plan version {item.planVersion ?? item.revision} · {item.state} {item.model}{' '}
        {item.baseRevision?.slice(0, 10)}
      </p>
      {onInspect && (
        <button className="subtle" onClick={() => onInspect(item.id)}>
          Open this plan and its evidence
        </button>
      )}
      {!!item.requirementIds?.length && (
        <p className="small">Requirements · {item.requirementIds.join(', ')}</p>
      )}
      <Markdown text={item.scope} />
      {item.approach && (
        <>
          <strong>Approach and assumptions</strong>
          <Markdown text={item.approach} />
        </>
      )}
      {!!item.changes?.length && (
        <>
          <strong>Ordered changes</strong>
          <ol>
            {item.changes.map((change, changeIndex) => (
              <li key={changeIndex}>{change}</li>
            ))}
          </ol>
        </>
      )}
      {!!item.files?.length && (
        <>
          <strong>Approved file scope</strong>
          <pre>{item.files.join('\n')}</pre>
        </>
      )}
      {item.exclusions && <p>Excludes {item.exclusions}</p>}
      {item.risks && (
        <p>
          <strong>Risks · </strong>
          {item.risks}
        </p>
      )}
      {item.rollback && (
        <p>
          <strong>Rollback · </strong>
          {item.rollback}
        </p>
      )}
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
      <ReviewEvidence item={item} />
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
      {item.state === 'Accepted' &&
        !item.integrated &&
        item.proxyApproved &&
        item.reviewDisposition?.startsWith('accept · ') &&
        state.board.context?.autonomy === 'Delegated' &&
        state.board.context.policy?.delivery === 'Merge' &&
        state.board.requests?.some((r) => r.id === item.requestId && r.status === 'Completed') && (
          <button
            disabled={locked || stale || !item.verified}
            onClick={() => {
              if (
                confirm(
                  'Mark this draft ready and merge the accepted commit ' + item.head + ' into ' + repo + '?'
                )
              )
                void submit('integrate', { itemId: item.id, head: item.head })
            }}
          >
            Integrate accepted pull request
          </button>
        )}
      {item.pullNumber && !stale && (
        <div className="actions wrap">
          <button disabled={locked} onClick={() => submit('inspect', { itemId: item.id })}>
            Refresh evidence
          </button>
          <button
            disabled={locked || !model}
            onClick={() => submit('inspect', { itemId: item.id, review: true, model: reviewModel || model })}
          >
            Independent review
          </button>
        </div>
      )}
      <details>
        <summary>
          Time spent ·{' '}
          {item.attentionMinutes != null
            ? item.attentionMinutes + ' min recorded'
            : estimate
              ? estimate + ' min estimated'
              : 'optional'}
        </summary>
        <p className="small">
          Used in Analytics to measure developer effort per accepted change. Estimates count interactions here
          with gaps under 30 seconds. Adjust to include planning, review and rework. Exclude time waiting for
          agents.
        </p>
        <label>
          Active human minutes
          <input
            type="number"
            min="0"
            max="100000"
            value={minutes}
            onChange={(e) => setMinutes(e.target.value)}
            placeholder={String(item.attentionMinutes ?? estimate ?? 'Optional')}
          />
        </label>
        {['Accepted', 'Cancelled', 'Superseded'].includes(item.state) ? (
          <button
            disabled={locked || minutes === ''}
            onClick={async () => {
              if (await submit('attention', { itemId: item.id, minutes: Number(minutes) })) setMinutes('')
            }}
          >
            Save minutes
          </button>
        ) : (
          <small>Recorded when accepting or cancelling this task.</small>
        )}
      </details>
      {['Draft', 'Review', 'Blocked'].includes(item.state) && (
        <>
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
