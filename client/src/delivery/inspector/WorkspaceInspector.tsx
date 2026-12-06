import { ReviewEvidence, safeReview } from '../ReviewEvidence'
import { useMemo, useState, useRef, useEffect } from 'react'
import {
  ArrowDown,
  ArrowRight,
  Check,
  CircleDot,
  Clock3,
  Download,
  FileText,
  GitBranch,
  GitPullRequest,
  History,
  Link2,
  ShieldAlert,
  X
} from 'lucide-react'
import { imageUrl, type BoardData, type Item, type Submit } from '../api'
import { Markdown } from '../Markdown'
import './WorkspaceInspector.css'

type Props = {
  state: BoardData
  onClose: () => void
  initialId?: string
  submit: Submit
  locked: boolean
}

type RequestRecord = NonNullable<BoardData['board']['requests']>[number]
type Requirement = RequestRecord['requirements'][number]

const safe = (value = '') =>
  value
    .replace(/\bBearer\s+[A-Za-z0-9._~+/=-]+/gi, 'Bearer [redacted]')
    .replace(
      /\b(api[_ -]?key|access[_ -]?token|refresh[_ -]?token|password|secret)\s*[:=]\s*\S+/gi,
      '$1=[redacted]'
    )
    .replace(/([?&](?:access_token|token|key|secret|password)=)[^&\s]+/gi, '$1[redacted]')
    .replace(/\bgh[pousr]_[A-Za-z0-9]{12,}\b/g, '[redacted token]')
    .replace(/\beyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\b/g, '[redacted token]')
    .replace(/\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b/gi, '[redacted email]')

const statusFor = (item: Item) => {
  if (item.integrated && item.state === 'Accepted') return 'Integrated'
  if (item.state === 'Draft') return 'Waiting for a decision'
  if (item.state === 'Queued') return 'Queued'
  if (['Running', 'Remote'].includes(item.state)) return 'Active'
  if (item.state === 'Review') return 'Reviewing'
  if (item.state === 'Blocked') return 'Blocked'
  if (item.state === 'Accepted') return 'Accepted'
  if (item.state === 'Cancelled' || item.state === 'Superseded') return item.state
  return item.state || 'Unknown'
}

const statusClass = (status: string) => status.toLowerCase().replaceAll(' ', '-')

const MarkdownLink = ({ value }: { value?: string }) => {
  if (!value) return null
  if (value.startsWith('Request ')) return <span title={value}>Original brief</span>
  const safeValue = safe(value)
  return /^https?:\/\//i.test(safeValue) ? (
    <a href={safeValue} target="_blank" rel="noreferrer">
      {safeValue}
      <Link2 size={13} />
    </a>
  ) : (
    <span>{safeValue}</span>
  )
}

const revisionsFor = (item: Item, items: Item[]) => {
  const revisions = [item]
  let previous = item.previousId
  while (previous && revisions.length < 20) {
    const entry = items.find((candidate) => candidate.id === previous)
    if (!entry || revisions.some((candidate) => candidate.id === entry.id)) break
    revisions.push(entry)
    previous = entry.previousId
  }
  return revisions
}

function exportContext(state: BoardData, request: RequestRecord, items: Item[]) {
  const data = {
    project: state.project.name || state.project.repository,
    source: request.id,
    original_request: request.text,
    corrections: request.corrections ?? [],
    project_knowledge: state.board.context?.knowledge || '',
    context_sources: request.contextSources ?? [],
    requirements: request.requirements,
    decisions: state.board.questions
      .filter((q) => q.requestId === request.id)
      .map((q) => ({
        id: q.id,
        question: q.text,
        answer: q.answer ?? null,
        owner: q.automatic ? 'proxy' : 'developer',
        version: q.version
      })),
    plans: items.map((i) => ({
      id: i.id,
      revision: i.planVersion,
      title: i.title,
      repository: i.repository,
      requirements: i.requirementIds,
      dependencies: i.dependencies,
      files: i.files,
      scope: i.scope,
      acceptance: i.acceptance,
      state: i.state,
      head: i.head,
      verified: i.verified,
      integrated: i.integrated
    }))
  }
  // YAML 1.2 accepts JSON flow values. Quote every untrusted scalar, including multiline text.
  const yaml = Object.entries(data)
    .map(
      ([key, value]) => key + ': ' + JSON.stringify(value, (_, v) => (typeof v === 'string' ? safe(v) : v))
    )
    .join('\n')
  const link = document.createElement('a')
  link.href = URL.createObjectURL(new Blob([yaml + '\n'], { type: 'application/yaml' }))
  link.download = 'request-' + request.id + '.yaml'
  link.click()
  URL.revokeObjectURL(link.href)
}

function exportMarkdown(state: BoardData, request: RequestRecord | undefined, items: Item[]) {
  const title =
    request?.text ||
    (items.length ? 'Standalone tasks' : '') ||
    state.project.name ||
    state.project.repository
  const requirements = request?.requirements || []
  const lines = [
    `# ${safe(title)}`,
    '',
    `Project: ${safe(state.project.name || state.project.repository)}`,
    `Request: ${safe(request?.id || 'Project overview')}`,
    `Status: ${safe(request?.status || 'Current')}`,
    '',
    '## Requirements and coverage'
  ]
  if (!requirements.length) lines.push('- No structured requirements recorded.')
  for (const requirement of requirements) {
    const linked = items.filter((item) => item.requirementIds?.includes(requirement.id))
    const coverage = !linked.length
      ? 'Unmapped'
      : linked.some((item) => statusFor(item) === 'Blocked')
        ? 'Blocked'
        : linked.every((item) => ['Verified', 'Accepted', 'Integrated'].includes(statusFor(item)))
          ? 'Verified'
          : linked.some((item) => ['Active', 'Reviewing', 'Queued'].includes(statusFor(item)))
            ? 'In progress'
            : 'Planned'
    lines.push(
      `- **${safe(requirement.id)} · ${coverage}** — ${safe(requirement.text)}${requirement.source ? ` (source: ${safe(requirement.source)})` : ''}`
    )
  }
  for (const item of items) {
    const revisions = revisionsFor(item, state.board.items)
    lines.push(
      '',
      `## ${safe(item.title)}`,
      '',
      `- Status: ${safe(statusFor(item))}`,
      `- Plan revision: ${item.planVersion ?? item.revision}`,
      `- Repository/base: ${safe(item.repository || state.project.repository)} / ${safe(item.baseRevision || 'not recorded')}`,
      `- Dependencies: ${item.dependencies.map((id) => safe(state.board.items.find((t) => t.id === id)?.title || id)).join(', ') || 'None'}`,
      `- Requirements: ${item.requirementIds?.map(safe).join(', ') || 'Not linked'}`,
      '',
      '### Purpose',
      safe(item.scope),
      '',
      '### Tests and acceptance',
      safe(item.acceptance),
      `Verified: ${item.verified ? 'Yes' : 'Not recorded'}`,
      '',
      '### Evidence',
      safe(item.evidence || item.result || 'No verification evidence recorded.'),
      item.review ? `Independent review: ${safe(safeReview(item.review))}` : '',
      '',
      '### Changes and files',
      ...(item.changes?.length
        ? item.changes.map((change) => `- ${safe(change)}`)
        : ['- No ordered changes recorded.']),
      ...(item.files?.length
        ? item.files.map((file) => '- `' + safe(file) + '`')
        : ['- No proposed files recorded.']),
      '',
      '### Context',
      safe(item.approach || ''),
      '',
      '### Risks and rollback',
      `Risks: ${safe(item.risks || 'Not recorded')}`,
      `Rollback: ${safe(item.rollback || 'Not recorded')}`,
      '',
      '### Revisions',
      ...revisions.map(
        (revision) =>
          `- Plan ${revision.planVersion ?? revision.revision} · ${safe(revision.state)} · ${safe(revision.id)}`
      )
    )
  }
  lines.push(
    '',
    '## Project context',
    '',
    safe(state.project.goal),
    '',
    safe(state.board.context?.knowledge || 'No project knowledge recorded.'),
    '',
    '### Context sources',
    ...(request?.contextSources?.length
      ? request.contextSources.map((source) => `- ${safe(source)}`)
      : ['- No structured source references recorded.']),
    '',
    '## Activity and evidence'
  )
  const history = state.board.history.filter((message) => (message.requestId || '') === (request?.id || ''))
  for (const message of history)
    lines.push(`- ${safe(message.at)} · ${safe(message.role)}: ${safe(message.text)}`)
  for (const item of items) {
    if (item.result) lines.push(`- ${safe(item.title)} result: ${safe(item.result)}`)
    if (item.review) lines.push(`- ${safe(item.title)} independent review: ${safe(safeReview(item.review))}`)
  }
  const blob = new Blob([lines.join('\n')], { type: 'text/markdown;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = `${(state.project.name || 'workspace').replace(/[^a-z0-9-_]+/gi, '-').toLowerCase()}-plan.md`
  anchor.click()
  URL.revokeObjectURL(url)
}

export function WorkspaceInspector({ state, onClose, initialId, submit, locked }: Props) {
  const modal = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = modal.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])
  const requests = (state.board.requests || []) as RequestRecord[]
  const standalone = state.board.items.some((t) => !t.requestId)
  const [selectedRequestId, setSelectedRequestId] = useState(() =>
    state.board.items.some((t) => t.id === initialId && !t.requestId)
      ? ''
      : state.board.items.find((t) => t.id === initialId)?.requestId ||
        requests.find((request) => request.id === initialId)?.id ||
        requests.at(-1)?.id ||
        ''
  )
  const request = requests.find((candidate) => candidate.id === selectedRequestId)
  const requestItems = useMemo(() => {
    const filtered = state.board.items.filter((item) => (item.requestId || '') === (request?.id || ''))
    return filtered
  }, [state.board.items, request?.id])
  const [selectedItemId, selectItem] = useState(
    initialId || requestItems.find((t) => t.state !== 'Superseded')?.id || requestItems[0]?.id || ''
  )
  const item = requestItems.find((candidate) => candidate.id === selectedItemId) || requestItems[0]
  const revisions = item ? revisionsFor(item, state.board.items) : []
  const [compare, setCompare] = useState(false)
  const [section, commentOn] = useState('')
  const [note, setNote] = useState('')
  const [amendOpen, setAmendOpen] = useState(false)
  const requirements = request?.requirements || []
  const timeline = state.board.history
    .filter((entry) => (entry.requestId || '') === (request?.id || ''))
    .slice()
    .reverse()

  const repos = (state.board.context?.repositories?.length || 0) + (state.project.localOnly ? 0 : 1)
  const itemStatus = (candidate: Item) => statusFor(candidate)
  const reqItems = (requirement: Requirement) =>
    requestItems.filter(
      (candidate) => candidate.state !== 'Superseded' && candidate.requirementIds?.includes(requirement.id)
    )
  const coverage = (requirement: Requirement) => {
    const matches = reqItems(requirement)
    if (!matches.length) return 'Unmapped'
    if (matches.some((candidate) => statusFor(candidate) === 'Blocked')) return 'Blocked'
    if (matches.every((candidate) => ['Verified', 'Accepted', 'Integrated'].includes(statusFor(candidate))))
      return 'Verified'
    if (matches.some((candidate) => ['Active', 'Reviewing', 'Queued'].includes(statusFor(candidate))))
      return 'In progress'
    return 'Planned'
  }

  return (
    <dialog className="inspector-dialog" aria-label="Workflow and plans" ref={modal} onCancel={onClose}>
      <section className="workspace-inspector" aria-label="Project workspace inspector">
        <header className="inspector-head">
          <div>
            <p className="eyebrow">Project visibility</p>
            <h2>
              {request?.text ||
                (standalone ? 'Standalone tasks' : '') ||
                state.project.name ||
                state.project.repository}
            </h2>
            <p className="inspector-subtitle">
              {request?.status || 'Project overview'} · {requestItems.length} work{' '}
              {requestItems.length === 1 ? 'item' : 'items'}
            </p>
          </div>
          <button className="icon-button" aria-label="Close project inspector" onClick={onClose}>
            <X size={18} />
          </button>
        </header>

        <div className="inspector-toolbar">
          {requests.length + (standalone ? 1 : 0) > 1 && (
            <label>
              Request
              <select
                value={selectedRequestId}
                onChange={(event) => {
                  setSelectedRequestId(event.target.value)
                  const next = state.board.items.find(
                    (candidate) =>
                      (candidate.requestId || '') === event.target.value && candidate.state !== 'Superseded'
                  )
                  selectItem(next?.id || '')
                }}
              >
                {standalone && <option value="">Standalone tasks</option>}
                {requests.map((record) => (
                  <option key={record.id} value={record.id}>
                    {record.text.slice(0, 100)} · {record.status}
                  </option>
                ))}
              </select>
            </label>
          )}
          {request && (
            <button onClick={() => exportContext(state, request, requestItems)}>
              <Download size={15} /> Export context YAML
            </button>
          )}
          <button onClick={() => exportMarkdown(state, request, requestItems)}>
            <Download size={15} /> Export Markdown
          </button>
        </div>

        <div className="inspector-grid">
          <div className="inspector-main">
            <section className="inspector-section">
              <div className="section-heading">
                <h3>
                  <GitBranch size={16} /> Workflow
                </h3>
                <span>
                  {requestItems.length} {requestItems.length === 1 ? 'item' : 'items'}
                </span>
              </div>
              {requestItems.length ? (
                <div
                  className="dependency-map"
                  role="list"
                  aria-label="Clickable workflow dependency diagram"
                >
                  {requestItems.map((candidate, index) => {
                    const status = itemStatus(candidate)
                    const dependencies = candidate.dependencies
                      .map((id) => state.board.items.find((entry) => entry.id === id))
                      .filter(Boolean) as Item[]
                    const selected = item?.id === candidate.id
                    return (
                      <div className="dependency-row" key={candidate.id} role="listitem">
                        <button
                          className={`dependency-node ${selected ? 'selected' : ''}`}
                          aria-pressed={selected}
                          onClick={() => {
                            selectItem(candidate.id)
                            setAmendOpen(false)
                          }}
                        >
                          <span className={`status-dot ${statusClass(status)}`} aria-hidden="true" />
                          <span className="node-copy">
                            <strong>{candidate.title}</strong>
                            <small>
                              {status} · Plan version {candidate.planVersion ?? candidate.revision}
                            </small>
                          </span>
                          {candidate.pullNumber ? <GitPullRequest size={15} /> : <CircleDot size={15} />}
                        </button>
                        <span className="dependency-meta">
                          {dependencies.length ? (
                            <>Depends on {dependencies.map((dependency) => dependency.title).join(', ')}</>
                          ) : index === 0 ? (
                            'Project entry point'
                          ) : (
                            'No prerequisites'
                          )}
                          {candidate.requirementIds?.length
                            ? ` · ${candidate.requirementIds.length} requirements`
                            : ''}
                        </span>
                        {requestItems[index + 1]?.dependencies.includes(candidate.id) && (
                          <span className="flow-edge" aria-hidden="true">
                            <ArrowDown size={14} />
                          </span>
                        )}
                      </div>
                    )
                  })}
                </div>
              ) : (
                <p className="empty-note">No work items are recorded for this request yet.</p>
              )}
            </section>

            <section className="inspector-section">
              <div className="section-heading">
                <h3>
                  <Check size={16} /> Requirements and coverage
                </h3>
                <span>{requirements.length} requirements</span>
              </div>
              {requirements.length ? (
                <ul className="coverage-list">
                  {requirements.map((requirement) => {
                    const status = coverage(requirement)
                    return (
                      <li key={requirement.id}>
                        <div className="coverage-title">
                          <strong>{requirement.id}</strong>
                          <span className={`coverage-state ${statusClass(status)}`}>{status}</span>
                        </div>
                        <p>{requirement.text}</p>
                        <div className="source-line">
                          <MarkdownLink value={requirement.source} />
                          {reqItems(requirement).map((linked) => (
                            <button
                              key={linked.id}
                              className="inline-link"
                              onClick={() => selectItem(linked.id)}
                            >
                              {linked.title}
                            </button>
                          ))}
                        </div>
                      </li>
                    )
                  })}
                </ul>
              ) : (
                <p className="empty-note">No structured requirements are attached to this request.</p>
              )}
              {requirements.some((requirement) => coverage(requirement) === 'Unmapped') && (
                <p className="coverage-warning">
                  <ShieldAlert size={15} /> Unmapped requirements remain visible before implementation.
                </p>
              )}
            </section>

            <section className="inspector-section project-context-section">
              <div className="section-heading">
                <h3>
                  <FileText size={16} /> Project knowledge and context
                </h3>
                <span>
                  {repos} {repos === 1 ? 'repository' : 'repositories'}
                </span>
              </div>
              <p>{state.project.goal}</p>
              <Markdown text={state.board.context?.knowledge || 'No project knowledge recorded.'} />
              {request?.contextSources?.length ? (
                <ul className="context-sources">
                  {request.contextSources.map((source) => (
                    <li key={source}>
                      <MarkdownLink value={source} />
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="empty-note">No source references recorded for this request.</p>
              )}
              {state.board.context?.repositories.map((repository) => (
                <p className="source-line" key={repository.repository}>
                  <strong>{repository.role}</strong> · {repository.repository}/{repository.folder}
                </p>
              ))}
              {state.board.decisions.length > 0 && (
                <details>
                  <summary>Saved project decisions · {state.board.decisions.length}</summary>
                  <ul>
                    {state.board.decisions.map((decision, index) => (
                      <li key={index}>{safe(decision)}</li>
                    ))}
                  </ul>
                </details>
              )}
            </section>

            <section className="inspector-section">
              <div className="section-heading">
                <h3>
                  <History size={16} /> Redacted activity
                </h3>
                <span>{timeline.length} records</span>
              </div>
              {timeline.length ? (
                <ol className="activity-list">
                  {timeline.map((entry, index) => (
                    <li key={`${entry.at}-${index}`}>
                      <span className="activity-mark">
                        <Clock3 size={13} />
                      </span>
                      <div>
                        <strong>{entry.role}</strong>
                        <p>{safe(entry.text)}</p>
                        {entry.steps
                          ?.filter((step) => !['success', 'failure'].includes(step.kind))
                          .map((step, stepIndex) => (
                            <p className="activity-event" key={stepIndex}>
                              <code>{step.kind}</code> {safe(step.text)}{' '}
                              <time>{new Date(step.at).toLocaleString()}</time>
                            </p>
                          ))}
                        {entry.questionIds?.length ? (
                          <span className="source-ref">Questions: {entry.questionIds.join(', ')}</span>
                        ) : null}
                        {entry.requestId ? (
                          <span className="source-ref">Request {entry.requestId}</span>
                        ) : null}
                      </div>
                      <time>{new Date(entry.at).toLocaleString()}</time>
                    </li>
                  ))}
                </ol>
              ) : (
                <p className="empty-note">No activity has been recorded for this request.</p>
              )}
            </section>
            {state.board.questions.some((question) => (question.requestId || '') === (request?.id || '')) && (
              <section className="inspector-section">
                <div className="section-heading">
                  <h3>Questions and recorded answers</h3>
                </div>
                <ul className="question-records">
                  {state.board.questions
                    .filter((question) => (question.requestId || '') === (request?.id || ''))
                    .map((question) => (
                      <li key={question.id}>
                        <strong>{safe(question.text)}</strong>
                        <p>{question.answer ? safe(question.answer) : 'Open · awaiting a decision'}</p>
                        {question.recommendation && <p>Recommendation: {safe(question.recommendation)}</p>}
                        {question.proxyNote && <p>Workflow note: {safe(question.proxyNote)}</p>}
                      </li>
                    ))}
                </ul>
              </section>
            )}
          </div>

          <aside className="document-panel" aria-label="Versioned implementation document">
            {item ? (
              <>
                <div className="section-heading">
                  <h3>
                    <FileText size={16} /> Implementation document
                  </h3>
                  <span>Plan version {item.planVersion ?? item.revision}</span>
                </div>
                <h4>{item.title}</h4>
                <a href={'#' + state.project.id + '/Plan/' + item.id}>Link to this revision</a>
                {item.checkedAt && (
                  <p className="document-meta">
                    GitHub last checked {new Date(item.checkedAt).toLocaleString()} ·{' '}
                    {safe(item.result || 'No status reported')}
                  </p>
                )}
                <p className="document-meta">
                  {item.repository || state.project.repository} · base{' '}
                  {item.baseRevision?.slice(0, 10) || 'not recorded'} · {statusFor(item)}
                </p>
                <section>
                  <h5>Purpose</h5>
                  <Markdown text={item.scope} />
                </section>
                <section>
                  <h5>Requirements</h5>
                  {item.requirementIds?.length ? (
                    item.requirementIds.map((id) => {
                      const req = requirements.find((requirement) => requirement.id === id)
                      return (
                        <p className="requirement-ref" key={id}>
                          <strong>{id}</strong> {req?.text || 'Requirement detail unavailable'}{' '}
                          {req?.source && <MarkdownLink value={req.source} />}
                        </p>
                      )
                    })
                  ) : (
                    <p className="empty-note">No linked requirements recorded.</p>
                  )}
                </section>
                {item.approach && (
                  <section>
                    <h5>Approach and assumptions</h5>
                    <Markdown text={item.approach} />
                  </section>
                )}
                {item.contracts && (
                  <section>
                    <h5>Interface contracts</h5>
                    <Markdown text={item.contracts} />
                  </section>
                )}
                {!!item.validation?.length && (
                  <section>
                    <h5>Verification steps</h5>
                    <ol>
                      {item.validation.map((v, i) => (
                        <li key={i}>{v}</li>
                      ))}
                    </ol>
                  </section>
                )}
                {item.sentBrief && (
                  <details>
                    <summary>Exact brief sent to GitHub</summary>
                    <pre>{safe(item.sentBrief)}</pre>
                  </details>
                )}
                <section>
                  <h5>Dependencies</h5>
                  {item.dependencies.length ? (
                    <ul>
                      {item.dependencies.map((id) => {
                        const dependency = state.board.items.find((candidate) => candidate.id === id)
                        return (
                          <li key={id}>
                            <button
                              className="inline-link"
                              onClick={() => dependency && selectItem(dependency.id)}
                            >
                              {dependency?.title || id}
                            </button>{' '}
                            · {dependency ? statusFor(dependency) : 'Missing reference'}
                          </li>
                        )
                      })}
                    </ul>
                  ) : (
                    <p className="empty-note">No dependencies.</p>
                  )}
                </section>
                <section>
                  <h5>Ordered changes</h5>
                  {item.changes?.length ? (
                    <ol>
                      {item.changes.map((change, index) => (
                        <li key={index}>{change}</li>
                      ))}
                    </ol>
                  ) : (
                    <p className="empty-note">No ordered change list recorded.</p>
                  )}
                </section>
                <section>
                  <h5>Files · repository and base</h5>
                  <p>
                    {item.repository || state.project.repository} · {item.baseRevision || 'base not recorded'}
                  </p>
                  {item.files?.length ? (
                    <ul className="file-list">
                      {item.files.map((file, i) => (
                        <li key={file}>
                          {item.fileActions?.[i]} <code>{file}</code>
                        </li>
                      ))}
                    </ul>
                  ) : (
                    <p className="empty-note">No proposed files recorded.</p>
                  )}
                </section>
                <section>
                  <h5>Acceptance, tests and evidence</h5>
                  <Markdown text={item.acceptance} />
                  <ReviewEvidence
                    item={{
                      ...item,
                      evidence: item.evidence ? safe(item.evidence) : undefined,
                      result: item.result ? safe(item.result) : undefined
                    }}
                  />
                  {state.board.history
                    .filter((entry) => entry.screenshot?.itemId === item.id)
                    .map(
                      (entry) =>
                        entry.screenshot && (
                          <figure className="inspector-screenshot" key={entry.screenshot.id}>
                            <img
                              src={imageUrl(state.project.id, entry.screenshot.id)}
                              alt={`Screenshot captured from ${safe(entry.screenshot.source)}`}
                            />
                            <figcaption>
                              {safe(entry.screenshot.source)} ·{' '}
                              {entry.screenshot.mobile ? 'Mobile' : 'Desktop'} · {entry.at}
                            </figcaption>
                          </figure>
                        )
                    )}
                  {item.pullNumber && (
                    <a
                      href={`https://github.com/${item.repository || state.project.repository}/pull/${item.pullNumber}`}
                      target="_blank"
                      rel="noreferrer"
                    >
                      Pull request #{item.pullNumber} <Link2 size={13} />
                    </a>
                  )}
                  {item.remoteId && (
                    <a
                      href={`https://github.com/${item.repository || state.project.repository}/copilot/tasks/${encodeURIComponent(item.remoteId)}`}
                      target="_blank"
                      rel="noreferrer"
                    >
                      Provider task <Link2 size={13} />
                    </a>
                  )}
                </section>
                {(item.risks || item.rollback || item.exclusions) && (
                  <section>
                    <h5>Risks and rollback</h5>
                    <p>{item.risks || 'No risks recorded.'}</p>
                    <p>Rollback: {item.rollback || 'Not recorded'}</p>
                    {item.exclusions && <p>Excludes: {item.exclusions}</p>}
                  </section>
                )}
                {revisions.length > 1 && (
                  <section>
                    <div className="section-heading">
                      <h5>
                        <History size={14} /> Revision history
                      </h5>
                      <button
                        className="subtle-button"
                        aria-expanded={compare}
                        onClick={() => setCompare((value) => !value)}
                      >
                        {compare ? 'Hide comparison' : 'Compare previous'}
                      </button>
                    </div>
                    <ol className="revision-list">
                      {revisions.map((revision) => (
                        <li key={revision.id}>
                          <strong>v{revision.planVersion ?? revision.revision}</strong> · {revision.state}{' '}
                          {revision.id === item.id ? '· current' : ''}
                        </li>
                      ))}
                    </ol>
                    {compare && revisions[1] && (
                      <div className="revision-compare">
                        <strong>Previous plan · v{revisions[1].planVersion ?? revisions[1].revision}</strong>
                        <Markdown text={revisions[1].scope} />
                        <p>Acceptance: {revisions[1].acceptance}</p>
                        <p>Changes: {(revisions[1].changes || []).join('; ') || 'none recorded'}</p>
                        <strong>Current plan · v{item.planVersion ?? item.revision}</strong>
                        <Markdown text={item.scope} />
                        <p>Acceptance: {item.acceptance}</p>
                        <p>Changes: {(item.changes || []).join('; ') || 'none recorded'}</p>
                        <p>
                          Files: {(revisions[1].files || []).join(', ') || 'none recorded'} →{' '}
                          {(item.files || []).join(', ') || 'none recorded'}
                        </p>
                        <p>
                          Requirements: {(revisions[1].requirementIds || []).join(', ') || 'none'} →{' '}
                          {(item.requirementIds || []).join(', ') || 'none'}
                        </p>
                      </div>
                    )}
                  </section>
                )}
                {['Draft', 'Review', 'Blocked'].includes(item.state) && (
                  <section className="amend-section">
                    <button
                      className="subtle-button"
                      aria-expanded={amendOpen}
                      onClick={() => setAmendOpen((value) => !value)}
                      disabled={locked}
                    >
                      Request a plan revision
                    </button>
                    {amendOpen && (
                      <form
                        onSubmit={async (event) => {
                          event.preventDefault()
                          if (!note.trim()) return
                          const ok = await submit('amend', {
                            itemId: item.id,
                            note: (section ? section + ' · ' : '') + note.trim()
                          })
                          if (ok) {
                            setNote('')
                            setAmendOpen(false)
                          }
                        }}
                      >
                        <label>
                          Plan section
                          <select value={section} onChange={(e) => commentOn(e.target.value)}>
                            <option value="">Whole plan</option>
                            {['Scope', 'Files', 'Approach', 'Contracts', 'Tests', 'Risks', 'Rollback'].map(
                              (k) => (
                                <option key={k}>{k}</option>
                              )
                            )}
                          </select>
                        </label>
                        <label>
                          What should change?
                          <textarea
                            value={note}
                            onChange={(event) => setNote(event.target.value)}
                            maxLength={1970}
                            required
                          />
                        </label>
                        <button className="primary" disabled={locked || !note.trim()}>
                          Revise this task and impacted dependents
                        </button>
                      </form>
                    )}
                  </section>
                )}
                {item.proxyNote && (
                  <section>
                    <h5>Workflow decision note</h5>
                    <p>{safe(item.proxyNote)}</p>
                  </section>
                )}
              </>
            ) : (
              <p className="empty-note">Select a work item to inspect its versioned plan.</p>
            )}
          </aside>
        </div>
        <footer className="inspector-footer">
          <span>
            {state.board.context?.knowledge
              ? 'Project knowledge is available'
              : 'No project knowledge recorded'}{' '}
            · {repos} {repos === 1 ? 'repository' : 'repositories'}
          </span>
          <button className="document-close" onClick={onClose}>
            Close inspector <ArrowRight size={15} />
          </button>
        </footer>
      </section>
    </dialog>
  )
}
