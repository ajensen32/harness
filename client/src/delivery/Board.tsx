import { useEffect, useState, useRef } from 'react'
import { ArrowLeft, ChevronRight, ListChecks, MessagesSquare, Plus, RefreshCw, Inbox } from 'lucide-react'
import { projectName } from '../projects/api'
import { api, type BoardData, type Submit, useInventory } from './api'
import { WorkerStats } from './WorkerStats'
import { Permissions } from './Permissions'
import { Task } from './Task'
import { Composer } from './Composer'
import { ContextEditor } from './ContextEditor'
import { Dialog } from '../Dialog'

export function Board({ id, initial }: { id: string; initial: string }) {
  const [state, set] = useState<BoardData>()
  const [error, fail] = useState('')
  const [busy, work] = useState('')
  const [tab, show] = useState(initial)
  const [text, write] = useState('')
  const [choice, choose] = useState('')
  const [manual, create] = useState(false)
  const runtime = useInventory(id)
  const [editing, edit] = useState(false)
  const [reply, answer] = useState<Record<string, string>>({})
  const ctrl = useRef<AbortController | null>(null)
  const models = runtime.data?.models || []
  const model =
    models.find((m) => m.id === choice)?.id ||
    models.find((m) => /haiku|flash/i.test(m.id))?.id ||
    models[0]?.id ||
    ''
  const account = runtime.data?.login || state?.board.context?.account || ''
  const context = state?.board.context || {
    name: state?.project.name || state?.project.repository || '',
    account,
    knowledge: '',
    repositories: [],
    autonomy: 'Supervised',
    autoReview: false,
    paused: false
  }
  useEffect(() => () => ctrl.current?.abort(), [])
  const active = state?.board.items.some((t) => ['Queued', 'Running', 'Remote'].includes(t.state)) ?? false
  const locked = !!busy || !!state?.board.items.some((t) => t.state === 'Running')

  useEffect(() => {
    const ctrl = new AbortController()
    const refresh = () =>
      api<BoardData>(encodeURIComponent(id), undefined, ctrl.signal)
        .then((next) => set((old) => (old && old.version > next.version ? old : next)))
        .catch((e) => {
          if (!ctrl.signal.aborted) fail(e.message)
        })
    void refresh()
    const timer = setInterval(refresh, active ? 3000 : 30000)
    return () => {
      ctrl.abort()
      clearInterval(timer)
    }
  }, [id, active])

  const submit: Submit = async (action, payload) => {
    if (!state || locked) return false
    ctrl.current = new AbortController()
    work(action)
    fail('')
    try {
      const next = await api<BoardData>(
        action,
        { ...payload, projectId: id, version: state.version },
        ctrl.current.signal
      )
      set(next)
      window.dispatchEvent(new Event('harness-update'))
      return true
    } catch (e) {
      fail(
        (e as Error).name === 'AbortError'
          ? 'Turn stopped. Your message is still here.'
          : (e as Error).message
      )
      return false
    } finally {
      work('')
    }
  }

  async function send(mode: string, files: unknown[], effort: string) {
    const decision = mode === 'Decision'
    if (
      decision &&
      state?.board.items.some((t) => ['Draft', 'Queued'].includes(t.state)) &&
      !confirm('This supersedes draft and queued work. Continue?')
    )
      return false
    const ok = await submit(
      decision ? 'decisions' : 'chat',
      decision ? { text } : { text, model, account, mode, plan: mode === 'Plan', files, effort }
    )
    if (ok) {
      write('')
      if (mode === 'Plan') show('Work plan')
    }
    return ok
  }
  if (!state)
    return (
      <section>
        <a href="#">Back to projects</a>
        <p>{error || 'Loading workspace…'}</p>
      </section>
    )
  const { project, board } = state
  const accepted = board.items.filter((t) => t.state === 'Accepted')
  const questions = (board.questions || []).filter((q) => !q.answer)
  const inbox = board.inbox.filter((i) => !i.dismissed)
  const tabs = [
    {
      name: 'Discussion',
      icon: MessagesSquare,
      count: board.history.filter((m) => m.role !== 'Settings').length
    },
    { name: 'Work plan', icon: ListChecks, count: board.items.length },
    { name: 'Inbox', icon: Inbox, count: inbox.length + questions.length }
  ]
  return (
    <div className="board">
      <a href="#" className="back">
        <ArrowLeft size={15} />
        All projects
      </a>
      <div className="row project-title">
        <h1>{board.context?.name || projectName(project)}</h1>
        <div className="actions">
          <button onClick={() => edit(true)}>Project settings</button>
          <button onClick={() => location.reload()} disabled={!!busy}>
            <RefreshCw size={14} />
            Refresh
          </button>
        </div>
      </div>
      <p className="goal">{project.goal}</p>
      <div className="board-layout">
        <aside>
          <nav aria-label="Project views">
            {tabs.map((t) => (
              <button key={t.name} aria-pressed={tab === t.name} onClick={() => show(t.name)}>
                <t.icon />
                {t.name}
                <span>{t.count}</span>
              </button>
            ))}
          </nav>
          <div className="context">
            <div className="kicker">Project context</div>
            <p className="path">
              {project.localPath ||
                (project.localOnly
                  ? 'Idea · link a repository to implement'
                  : 'GitHub · ' + project.repository)}
            </p>
            {!project.localOnly && (
              <a href={'https://github.com/' + project.repository} target="_blank" rel="noreferrer">
                View on GitHub <ChevronRight size={15} />
              </a>
            )}
            {context.repositories.map((r) => (
              <p className="path" key={r.repository}>
                {r.role} · {r.repository}/{r.folder}
              </p>
            ))}
            {context.knowledge && (
              <details>
                <summary>Knowledge</summary>
                <p>{context.knowledge}</p>
              </details>
            )}
            <h3>Decisions · {board.revision}</h3>
            {board.decisions.length ? (
              <ol>
                {board.decisions.map((d, i) => (
                  <li key={i}>{d}</li>
                ))}
              </ol>
            ) : (
              <p className="small">Save decisions here to carry them into future plans.</p>
            )}
          </div>
        </aside>
        <section className="panel">
          {(active || busy === 'chat' || busy === 'inspect') && <Permissions projectId={id} />}
          {error && <p role="alert">{error}</p>}
          {busy && (
            <p role="status">{busy === 'chat' ? 'Waiting for your agent…' : 'Updating the workspace…'}</p>
          )}
          {tab === 'Discussion' && (
            <>
              <div className="row">
                <h2>Discussion</h2>
                <button className="subtle" onClick={runtime.reload}>
                  <RefreshCw />
                  {runtime.data?.login || 'Check sign-in'}
                </button>
              </div>
              <p className="small">
                {runtime.error ||
                  runtime.data?.notice ||
                  (!runtime.data
                    ? 'Checking Copilot…'
                    : 'GitHub Copilot · ' + context.autonomy + (context.paused ? ' · dispatch paused' : ''))}
              </p>
              <div className="history">
                {!board.history.some((m) => m.role !== 'Settings') && (
                  <div className="starter">
                    <MessagesSquare size={25} />
                    <h3>What do you want to change?</h3>
                    <p>
                      Ask your agent to clarify the requirements, save a decision, or turn a request into
                      reviewable tasks.
                    </p>
                  </div>
                )}
                {board.history
                  .filter((m) => m.role !== 'Settings')
                  .reverse()
                  .map((m, i) => (
                    <article key={board.history.length - i}>
                      <strong>{m.role}</strong>
                      <time>{new Date(m.at).toLocaleString()}</time>
                      <p>{m.text}</p>
                    </article>
                  ))}
              </div>
              <Composer
                {...{ text, write, models, model, choose, busy, send }}
                stop={() => ctrl.current?.abort()}
                autonomy={context.autonomy}
                level={(autonomy) => void submit('context', { context: { ...context, autonomy } })}
              />
              <p className="small">
                {context.autonomy === 'Delegated'
                  ? 'Approved work can receive automatic independent review if enabled in project settings.'
                  : context.autonomy === 'Shadow'
                    ? 'Compare an AI recommendation with your decision. Only you approve work.'
                    : 'Review each draft before dispatch. No automatic implementation.'}
              </p>
            </>
          )}
          {tab === 'Work plan' && (
            <>
              <div className="row">
                <h2>Work plan</h2>
                <button disabled={locked} className="primary" onClick={() => create(true)}>
                  <Plus />
                  Add task
                </button>
              </div>
              <p className="small">
                Approve one task at a time. Integrate accepted changes before starting dependent tasks.
              </p>
              {!board.items.length && <p>Draft a plan in Discussion or add your first task here.</p>}
              {board.items.map((item, index) => (
                <Task key={item.id} {...{ item, index, state, locked, submit, model, account }} />
              ))}
            </>
          )}
          {tab === 'Inbox' && (
            <>
              <h2>Decisions & improvements</h2>
              {board.questions
                ?.filter((q) => q.automatic)
                .map((q) => (
                  <p key={q.id}>
                    Handled automatically · {q.text} — {q.answer}
                  </p>
                ))}
              {questions.map((q) => (
                <article key={q.id}>
                  <strong>{q.text}</strong>
                  {q.recommendation && <p>Copilot recommends {q.recommendation}</p>}
                  <form
                    onSubmit={async (e) => {
                      e.preventDefault()
                      if (await submit('decisions', { questionId: q.id, text: reply[q.id] }))
                        answer({ ...reply, [q.id]: '' })
                    }}
                  >
                    <label>
                      Answer
                      <textarea
                        required
                        maxLength={2000}
                        onChange={(e) => answer({ ...reply, [q.id]: e.target.value })}
                        value={reply[q.id] || ''}
                      />
                    </label>
                    <button disabled={locked}>Save answer as decision</button>
                  </form>
                </article>
              ))}
              <div className="metrics">
                <div>
                  <strong>{accepted.length}</strong>Accepted
                </div>
                <div>
                  <strong>{board.items.filter((t) => t.state === 'Blocked').length}</strong>Blocked
                </div>
                <div>
                  <strong>{board.items.filter((t) => t.state === 'Superseded').length}</strong>Superseded
                </div>
              </div>
              <WorkerStats items={board.items} />
              {!inbox.length && (
                <p>No open suggestions. Repeated blocked or superseded tasks trigger a review here.</p>
              )}
              {board.inbox.map(
                (i, index) =>
                  !i.dismissed && (
                    <article key={index}>
                      <strong>{i.reason}</strong>
                      <p>{i.proposal}</p>
                      {!!i.sources?.length && (
                        <details>
                          <summary>Supporting tasks · {i.sources.length}</summary>
                          {board.items.map(
                            (task, n) =>
                              i.sources?.includes(task.id) && (
                                <div key={task.id}>
                                  <p>
                                    #{n + 1} · {task.title}
                                  </p>
                                  <p className="small">{task.scope}</p>
                                  {task.result && <pre>{task.result}</pre>}
                                </div>
                              )
                          )}
                        </details>
                      )}
                      <div className="actions">
                        <button disabled={locked} onClick={() => submit('dismiss', { index })}>
                          Dismiss
                        </button>
                        <button
                          onClick={() => {
                            write(i.reason + '\n' + i.proposal)
                            show('Discussion')
                          }}
                        >
                          Discuss change
                        </button>
                      </div>
                    </article>
                  )
              )}
            </>
          )}
        </section>
      </div>
      {editing && (
        <ContextEditor
          initial={context}
          close={() => edit(false)}
          skills={runtime.data?.skills || []}
          {...{ submit, error }}
        />
      )}
      {manual && (
        <Dialog title="Add task" close={() => create(false)}>
          <form
            onSubmit={async (event) => {
              event.preventDefault()
              const fields = Object.fromEntries(new FormData(event.currentTarget).entries())
              if (
                await submit('plans', {
                  tasks: [
                    {
                      ...fields,
                      files: String(fields.files)
                        .split('\\n')
                        .map((f) => f.trim())
                        .filter(Boolean),
                      dependsOn: []
                    }
                  ]
                })
              )
                create(false)
            }}
          >
            <label>
              Task title
              <input required name="title" maxLength={180} />
            </label>
            <label>
              Target repository
              <select name="repository">
                {[
                  ...(!project.localOnly ? [project.repository] : []),
                  ...context.repositories.map((r) => r.repository)
                ].map((r) => (
                  <option key={r}>{r}</option>
                ))}
              </select>
            </label>
            <label>
              Proposed files, one per line
              <textarea name="files" placeholder="src/Example.cs" />
            </label>
            <label>
              Scope
              <textarea required name="scope" maxLength={4000} />
            </label>
            <label>
              Acceptance check
              <textarea required name="acceptance" maxLength={2000} />
            </label>
            {error && <p role="alert">{error}</p>}
            <button disabled={locked} className="primary">
              Save draft
            </button>
          </form>
        </Dialog>
      )}
    </div>
  )
}
