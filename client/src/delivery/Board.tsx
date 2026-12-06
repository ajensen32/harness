import { Monitor } from 'lucide-react'
import { BrowserPanel } from './BrowserPanel'
import { Sheet, useNarrow } from '../layout/Sheet'
import { defaultPolicy } from './Authority'
import './Decisions.css'
import { PreviewCapture } from './Screenshots'
import { QuestionForm } from './QuestionForm'
import { Transcript } from './Transcript'
import { Workflow } from './Workflow'
import { streamChat, type LiveTurn } from './api'
import { lazy, Suspense, useEffect, useState, useRef } from 'react'
import {
  ChevronRight,
  ListChecks,
  MessagesSquare,
  Plus,
  RefreshCw,
  Inbox,
  Settings2,
  PanelRight,
  Bot
} from 'lucide-react'
import { projectName } from '../projects/api'
import { api, type BoardData, type Submit, useInventory } from './api'
import { WorkerStats } from './WorkerStats'
import { Permissions } from './Permissions'
import { Task } from './Task'
import { Composer } from './Composer'
import { ContextEditor } from './ContextEditor'
import { Dialog } from '../Dialog'

const WorkspaceInspector = lazy(() =>
  import('./inspector/WorkspaceInspector').then(({ WorkspaceInspector }) => ({ default: WorkspaceInspector }))
)

export function Board({
  focusPlan,
  id,
  initial,
  retain,
  visible
}: {
  focusPlan?: string
  id: string
  initial: string
  retain: (id: string, active: boolean) => void
  visible: boolean
}) {
  const [state, set] = useState<BoardData>()
  const [error, fail] = useState('')
  const [busy, work] = useState('')
  const [tab, show] = useState(initial)
  const [turn, setTurn] = useState<LiveTurn>()
  const [steering, setSteering] = useState(false)
  const additions = useRef<string[]>([])
  const [text, write] = useState('')
  const keepOpen = !!turn || !!text
  useEffect(() => retain(id, keepOpen), [retain, id, keepOpen])
  useEffect(() => {
    if (visible) show(initial)
  }, [visible, initial])
  const [defaults, setDefaults] = useState<{ preferredModel?: string; reviewModel?: string }>({})
  const [choice, choose] = useState('')
  const [manual, create] = useState(false)
  const runtime = useInventory(id)
  const [flowOpen, toggleFlow] = useState(false)
  const narrow = useNarrow('(max-width: 1140px)')
  const [hiddenFlow, hideFlow] = useState(() => localStorage.getItem('workflow-pane') === 'closed')
  useEffect(() => toggleFlow(false), [narrow, visible])
  const flipWorkflow = () => {
    if (narrow) toggleFlow(!flowOpen)
    else {
      localStorage.setItem('workflow-pane', hiddenFlow ? 'open' : 'closed')
      hideFlow(!hiddenFlow)
    }
  }
  const [inspector, inspect] = useState<string>()
  useEffect(() => {
    if (visible && focusPlan) inspect(focusPlan)
  }, [visible, focusPlan])
  const [editing, edit] = useState(false)
  const ctrl = useRef<AbortController | null>(null)
  const models = runtime.data?.models || []
  const model =
    models.find((m) => m.id === choice)?.id ||
    models.find((m) => m.id === defaults.preferredModel)?.id ||
    models.find((m) => /haiku|flash/i.test(m.id))?.id ||
    models[0]?.id ||
    ''
  const account = runtime.data?.login || state?.board.context?.account || ''
  useEffect(() => {
    if (!account) return
    const ctrl = new AbortController()
    const read = () =>
      api<{ preferredModel?: string; reviewModel?: string }>(
        'tools/preferences?projectId=' + id + '&account=' + encodeURIComponent(account),
        undefined,
        ctrl.signal
      )
        .then(setDefaults)
        .catch(() => {
          if (!ctrl.signal.aborted) fail('Could not load model preferences.')
        })
    void read()
    window.addEventListener('tool-preferences', read)
    return () => {
      ctrl.abort()
      window.removeEventListener('tool-preferences', read)
    }
  }, [id, account])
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
  const active =
    !!state?.board.requests?.some((r) => !['Completed', 'Cancelled', 'Needs attention'].includes(r.status)) ||
    !!state?.board.items.some((t) => ['Queued', 'Running', 'Remote'].includes(t.state))
  const locked = !!busy || !!state?.board.items.some((t) => t.state === 'Running')

  useEffect(() => {
    if (!visible || busy) return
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
  }, [id, active, visible, busy])

  const submit: Submit = async (action, payload) => {
    if (!state || locked) return false
    ctrl.current = new AbortController()
    work(action)
    fail('')
    try {
      const body = { ...payload, projectId: id, version: state.version }
      const next =
        action === 'chat'
          ? await streamChat(body, ctrl.current.signal, (frame) => {
              setTurn((t) => {
                if (!t) return t
                if (frame.kind === 'start') return { ...t, id: frame.turnId }
                if (frame.kind === 'delta') return { ...t, answer: t.answer + frame.text }
                return { ...t, steps: [...t.steps, frame] }
              })
            })
          : await api<BoardData>(action, body, ctrl.current.signal)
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

  async function send(mode: string, files: unknown[], effort: string, prompt = text) {
    const decision = mode === 'Decision'
    if (
      decision &&
      state?.board.items.some((t) => ['Draft', 'Queued'].includes(t.state)) &&
      !confirm('This supersedes draft and queued work. Continue?')
    )
      return false
    if (turn) {
      if (!turn.id || steering) return false
      setSteering(true)
      fail('')
      const note = text
      write('')
      try {
        await api('steer', { projectId: id, turnId: turn.id, text: note }, ctrl.current?.signal)
        additions.current.push(note)
        setTurn(
          (current) =>
            current && {
              ...current,
              messages: [...current.messages, { role: 'You', text: note, at: new Date().toISOString() }]
            }
        )
        return true
      } catch (e) {
        write((current) => [note, current].filter(Boolean).join('\n'))
        fail('Context delivery unconfirmed. ' + (e as Error).message)
        return false
      } finally {
        setSteering(false)
      }
    }
    if (locked) return false
    if (decision) {
      const ok = await submit('decisions', { text })
      if (ok) write('')
      return ok
    }
    additions.current = []
    const message = prompt + files.map((f) => '\nAttached · ' + (f as { name: string }).name).join('')
    setTurn({
      messages: [{ role: 'You', text: message, at: new Date().toISOString() }],
      steps: [],
      answer: '',
      mode
    })
    write('')
    const ok = await submit('chat', {
      text: prompt,
      sourceKey: crypto.randomUUID(),
      model,
      account,
      mode,
      plan: mode === 'Plan',
      files,
      effort
    })
    const notes = additions.current
    if (!ok) write((current) => [prompt, ...notes, current].filter(Boolean).join('\n'))
    setTurn(undefined)
    return ok
  }
  if (!state)
    return (
      <section className={error ? 'panel' : 'panel loading-panel'}>
        {error && <a href="#">Back to projects</a>}
        <p role={error ? 'alert' : 'status'}>{error || 'Loading workspace…'}</p>
      </section>
    )
  const { project, board } = state
  const accepted = board.items.filter((t) => t.state === 'Accepted')
  const invalidates = board.items.some((t) => ['Draft', 'Queued'].includes(t.state))
  const renderQuestion = (questionId: string) => {
    const question = board.questions?.find((q) => q.id === questionId)
    return question && <QuestionForm key={questionId} {...{ question, submit, locked, invalidates }} />
  }
  const questions = (board.questions || []).filter((q) => !q.answer)
  const interrupted = board.requests?.filter((r) => r.status === 'Needs attention') ?? []
  const lastReply = board.history.findLast((m) =>
    ['You', 'Copilot', 'Planner', 'Improvement'].includes(m.role)
  )
  const resume = !lastReply?.requestId && !questions.length && !!lastReply?.questionIds?.length && !turn && (
    <button
      className="plan-link"
      disabled={locked || !!text || !model || !account}
      onClick={() => {
        show('Discussion')
        const mode = lastReply.resumeMode || 'Ask'
        void send(
          mode,
          [],
          '',
          mode === 'Plan' ? 'Draft the plan using my saved answers.' : 'Continue using my saved answers.'
        )
      }}
    >
      {lastReply.resumeMode === 'Plan' ? 'Plan with answers' : 'Continue with answers'}{' '}
      <ChevronRight size={15} />
    </button>
  )
  const inbox = board.inbox.filter((i) => !i.dismissed)
  const tabs = [
    {
      name: 'Discussion',
      icon: MessagesSquare,
      count: board.history.filter((m) => m.role !== 'Settings').length
    },
    { name: 'Work plan', icon: ListChecks, count: board.items.length },
    { name: 'Inbox', icon: Inbox, count: inbox.length + questions.length },
    { name: 'Browser', icon: Monitor, count: null }
  ]
  const workflow = (
    <>
      {' '}
      <Workflow
        onInspect={(id) => {
          toggleFlow(false)
          inspect(id)
        }}
        board={board}
        turn={turn}
        plan={() => {
          toggleFlow(false)
          show('Work plan')
        }}
      />
      <div className="context">
        <h2>Project context</h2>
        <p className="goal">{project.goal}</p>
        <p className="path">
          {project.localPath ||
            (project.localOnly ? 'Idea · link a repository to implement' : 'GitHub · ' + project.repository)}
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
        <h3>Decisions · {board.decisions.length}</h3>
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
    </>
  )
  return (
    <div className="board">
      <div className="row project-title">
        <h1>{board.context?.name || projectName(project)}</h1>
        <div className="actions">
          <button aria-label="Project visibility" onClick={() => inspect('')}>
            <ListChecks size={16} /> Plans &amp; files
          </button>
          <button
            className="icon"
            title="Project settings"
            aria-label="Project settings"
            disabled={!!busy}
            onClick={() => edit(true)}
          >
            <Settings2 />
          </button>
          <button
            className="icon"
            title="Refresh"
            aria-label="Refresh"
            onClick={() => location.reload()}
            disabled={!!busy}
          >
            <RefreshCw size={14} />
          </button>
        </div>
      </div>

      <nav aria-label="Project views">
        {tabs.map((t) => (
          <button key={t.name} aria-pressed={tab === t.name} onClick={() => show(t.name)}>
            <t.icon />
            {t.name}
            {t.count != null && <span>{t.count}</span>}
          </button>
        ))}
        <button
          className="flow-toggle"
          aria-label="Workflow"
          title="Toggle workflow"
          aria-expanded={narrow ? flowOpen : !hiddenFlow}
          onClick={flipWorkflow}
        >
          <PanelRight />
          <span>Workflow</span>
          {turn && <i className="turn-dot" />}
        </button>
      </nav>
      <div className={'board-layout' + (narrow || hiddenFlow ? ' single-column' : '')}>
        {!narrow && !hiddenFlow && <aside className="flow-pane">{workflow}</aside>}
        {narrow && flowOpen && visible && (
          <Sheet title="Project workflow" side="right" close={() => toggleFlow(false)}>
            {workflow}
          </Sheet>
        )}

        <section className={tab === 'Discussion' ? 'panel conversation' : 'panel'}>
          {(active || busy === 'chat' || busy === 'inspect') && <Permissions projectId={id} />}
          {error && <p role="alert">{error}</p>}
          {busy && busy !== 'chat' && <p role="status">Updating the workspace…</p>}
          <div hidden={tab !== 'Discussion'} className="discussion">
            <div className="chat-heading">
              <strong>
                <Bot /> GitHub Copilot
              </strong>
              <PreviewCapture {...{ submit, locked }} />
              <button className="subtle" disabled={!!busy} onClick={runtime.reload}>
                <RefreshCw />
                {runtime.data?.login || (runtime.error ? 'Check sign-in' : 'Connecting…')}
              </button>
            </div>
            {(runtime.error || runtime.data?.notice) && (
              <p className="small">{runtime.error || runtime.data?.notice || 'Checking Copilot…'}</p>
            )}
            <Transcript
              history={board.history}
              projectId={id}
              {...{ submit, locked }}
              renderQuestion={renderQuestion}
              visible={visible && tab === 'Discussion'}
              turn={turn}
              plan={(requestId) =>
                inspect(
                  board.items.find((t) => t.requestId === requestId && t.state !== 'Superseded')?.id || ''
                )
              }
            />
            {resume}
            {!turn && interrupted.length > 0 && (
              <details className="interrupted-requests">
                <summary>
                  {interrupted.length} {interrupted.length === 1 ? 'request needs' : 'requests need'}{' '}
                  attention
                </summary>
                {interrupted.map((r) => (
                  <div key={r.id} className="decision-progress">
                    <span>
                      <strong>{r.text.slice(0, 72)}</strong> · {r.error}
                    </span>
                    <button disabled={locked} onClick={() => submit('retry', { requestId: r.id })}>
                      Retry
                    </button>
                  </div>
                ))}
              </details>
            )}
            {!turn &&
              board.requests
                ?.filter(
                  (r) =>
                    ['Working', 'Planning', 'Continue', 'Amending'].includes(r.status) ||
                    (r.status === 'Delivery' && r.missingInventory)
                )
                .map((r) => (
                  <div key={r.id} className="decision-progress" role="status">
                    <strong>{r.status === 'Continue' ? 'Continuing with your answer' : r.status}</strong> ·{' '}
                    {r.error ||
                      (r.missingInventory
                        ? r.requirements.length + ' of ' + r.expectedRequirements + ' features inventoried'
                        : r.text.slice(0, 85))}{' '}
                    {r.status === 'Delivery' && r.missingInventory && (
                      <button disabled={locked} onClick={() => submit('retry', { requestId: r.id })}>
                        Retry
                      </button>
                    )}
                  </div>
                ))}
            <Composer
              skills={runtime.data?.skillCards}
              loadingModels={!runtime.data && !runtime.error}
              projectId={id}
              account={account}
              canSteer={!!turn?.id && !steering}
              steering={steering}
              {...{ text, write, models, model, choose, busy, send }}
              stop={() => {
                if (turn?.id)
                  void api('stop', { projectId: id, turnId: turn.id }).catch((e) => fail(e.message))
              }}
              autonomy={context.autonomy}
              level={(autonomy) =>
                void submit('context', {
                  context: {
                    ...context,
                    account: context.account || account,
                    autonomy,
                    policy: context.policy ?? defaultPolicy
                  }
                })
              }
            />
            <p className="small policy">
              {context.paused ? 'New dispatches paused. ' : ''}
              {context.autonomy === 'Delegated'
                ? 'The developer proxy handles permitted decisions. Change its authority in project settings.'
                : context.autonomy === 'Shadow'
                  ? 'Compare an AI recommendation with your decision. Only you approve work.'
                  : 'You approve each task before it runs in the cloud.'}
            </p>
          </div>
          {tab === 'Browser' && visible && (
            <BrowserPanel
              state={state}
              model={model}
              account={account}
              refresh={async () => set(await api<BoardData>(id))}
              discuss={(note) => {
                write(text ? text + '\n' + note : note)
                show('Discussion')
              }}
            />
          )}
          {tab === 'Work plan' && (
            <>
              <div className="row">
                <h2>Work plan</h2>
                <details>
                  <summary>Advanced</summary>
                  <button disabled={locked} onClick={() => create(true)}>
                    <Plus />
                    Add task
                  </button>
                </details>
              </div>
              <p className="small">
                Discussion creates implementation plans here. Each version describes the files and checks for
                one cloud task. Advanced lets you draft a standalone task manually.
              </p>
              {!board.items.length && <p>Draft a plan in Discussion or add your first task here.</p>}
              {board.items.map((item, index) => (
                <Task
                  onInspect={inspect}
                  key={item.id}
                  {...{ item, index, state, locked, submit, model, account }}
                  reviewModel={defaults.reviewModel}
                />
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
              {questions.map((q) => renderQuestion(q.id))}
              {resume}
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
      {visible && inspector !== undefined && (
        <Suspense fallback={<p role="status">Opening plans and files…</p>}>
          <WorkspaceInspector
            state={state}
            onClose={() => {
              inspect(undefined)
              if (focusPlan) location.hash = id
            }}
            initialId={inspector || undefined}
            submit={submit}
            locked={locked}
          />
        </Suspense>
      )}
      {visible && editing && (
        <ContextEditor
          initial={context}
          close={() => edit(false)}
          skills={runtime.data?.skills || []}
          {...{ submit, error }}
        />
      )}
      {visible && manual && (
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
