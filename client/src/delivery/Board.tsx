import { useEffect, useState } from 'react'
import { ArrowLeft, ChevronRight, ListChecks, MessagesSquare, Plus, RefreshCw, Send, Inbox } from 'lucide-react'
import { projectName } from '../projects/api'
import { api, type BoardData, type Submit, useInventory } from './api'
import { WorkerStats } from './WorkerStats'
import { Permissions } from './Permissions'
import { Task } from './Task'
import { Dialog } from '../Dialog'

export function Board({ id }: { id: string }) {
  const [state, set] = useState<BoardData>()
  const [error, fail] = useState('')
  const [busy, work] = useState('')
  const [tab, show] = useState('Discussion')
  const [text, write] = useState('')
  const [choice, choose] = useState('')
  const [manual, create] = useState(false)
  const runtime = useInventory(id)
  const provider = choice || (runtime.data?.copilot ? 'copilot' : runtime.data?.codex ? 'codex' : '')
  const active = state?.board.items.some(t => ['Queued', 'Running','Remote'].includes(t.state)) ?? false
  const locked = !!busy || !!state?.board.items.some(t => t.state === 'Running')

  useEffect(() => {
    const ctrl = new AbortController()
    const refresh = () => api<BoardData>(encodeURIComponent(id), undefined, ctrl.signal)
      .then(next => set(old => old && old.version > next.version ? old : next))
      .catch(e => { if (!ctrl.signal.aborted) fail(e.message) })
    void refresh()
    const timer = setInterval(refresh, active ? 3000 : 30000)
    return () => { ctrl.abort(); clearInterval(timer) }
  }, [id, active])

  const submit: Submit = async (action, payload) => {
    if (!state || locked) return false
    work(action)
    fail('')
    try {
      const next = await api<BoardData>(action, { ...payload, projectId: id, version: state.version })
      set(next)
      return true
    } catch (e) {
      fail((e as Error).message)
      return false
    } finally { work('') }
  }

  async function send(mode: 'question' | 'decision' | 'plan') {
    const plan = mode === 'plan'
    if (await submit(mode === 'decision' ? 'decisions' : 'chat', { text, provider, plan })) {
      write('')
      if (plan) show('Work plan')
    }
  }
  if (!state) return <section><a href="#">Back to projects</a><p>{error || 'Loading workspace…'}</p></section>
  const { project, board } = state
  const accepted = board.items.filter(t => t.state === 'Accepted')
  const inbox = board.inbox.filter(i => !i.dismissed)
  const tabs = [
    { name: 'Discussion', icon: MessagesSquare, count: board.history.length },
    { name: 'Work plan', icon: ListChecks, count: board.items.length },
    { name: 'Inbox', icon: Inbox, count: inbox.length }
  ]
  return <div className="board">
    <a href="#" className="back"><ArrowLeft size={15}/>All projects</a>
    <div className="row project-title">
      <h1>{projectName(project)}</h1>
      <button onClick={() => location.reload()} disabled={!!busy}><RefreshCw size={14}/>Refresh</button>
    </div>
    <p className="goal">{project.goal}</p>
    <div className="board-layout">
      <aside>
        <nav aria-label="Project views">{tabs.map(t => <button key={t.name} aria-pressed={tab === t.name} onClick={() => show(t.name)}>
          <t.icon/>{t.name}<span>{t.count}</span></button>)}</nav>
        <div className="context">
          <div className="kicker">Project context</div>
          <p className="path">{project.localPath || 'GitHub · ' + project.repository}</p>
          {!project.localOnly && <a href={'https://github.com/' + project.repository} target="_blank" rel="noreferrer">View on GitHub <ChevronRight size={15}/></a>}
          <h3>Decisions · {board.revision}</h3>
          {board.decisions.length ? <ol>{board.decisions.map((d,i) => <li key={i}>{d}</li>)}</ol> : <p className="small">Save decisions here to carry them into future plans.</p>}
        </div>
      </aside>
      <section className="panel">
        {(active || busy === 'chat' || busy === 'inspect') && <Permissions projectId={id}/>}
        {error && <p role="alert">{error}</p>}
        {busy && <p role="status">{busy === 'chat' ? 'Waiting for your agent…' : 'Updating the workspace…'}</p>}
        {tab === 'Discussion' && <>
          <div className="row"><h2>Discussion</h2><select aria-label="Planning agent" value={provider} onChange={e => choose(e.target.value)}>
            {!provider && <option value="">Select agent</option>}
            <option value="copilot">GitHub Copilot</option><option value="codex">Codex · ChatGPT</option>
          </select></div>
          <p className="small">{runtime.error || (!runtime.data ? 'Checking local sign-in…' :
            !provider ? 'Sign in locally to use AI, or add a task manually in Work plan.' :
            (provider === 'codex' ? runtime.data.codex : runtime.data.copilot) ?
            'Your selected provider receives project context. Use only an authorized account.' : 'This provider needs local sign-in.')}</p>
          <div className="history">{!board.history.length && <div className="starter">
            <MessagesSquare size={25}/><h3>What do you want to change?</h3>
            <p>Ask your agent to clarify the requirements, save a decision, or turn a request into reviewable tasks.</p>
          </div>}
          {board.history.slice().reverse().map((m,i) => <article key={board.history.length - i}>
            <strong>{m.role}</strong><time>{new Date(m.at).toLocaleString()}</time><p>{m.text}</p>
          </article>)}</div>
          <textarea aria-label="Project message" placeholder="Describe the outcome, constraints or next decision…" maxLength={8000}
            value={text} onChange={e => write(e.target.value)}/>
          <div className="actions wrap">
            <button disabled={locked || !text.trim() || text.length > 2000} onClick={() => {
              if (!board.items.some(t => ['Draft','Queued'].includes(t.state)) || confirm('Saving a decision supersedes draft and queued tasks. Continue?')) void send('decision')
            }}>Save decision</button>
            <button disabled={locked || !provider || !text.trim()} onClick={() => send('question')}><Send/>Ask agent</button>
            <button className="primary" disabled={locked || !provider || !text.trim()} onClick={() => send('plan')}><ListChecks/>Draft plan</button>
          </div>
        </>}
        {tab === 'Work plan' && <>
          <div className="row"><h2>Work plan</h2><button disabled={locked} className="primary" onClick={() => create(true)}><Plus/>Add task</button></div>
          <p className="small">Approve one task at a time. Integrate accepted changes before starting dependent tasks.</p>
          {!board.items.length && <p>Draft a plan in Discussion or add your first task here.</p>}
          {board.items.map((item, index) => <Task key={item.id} {...{ item, index, state, locked, submit, provider }} />)}
        </>}
        {tab === 'Inbox' && <>
          <h2>Improvement inbox</h2>
          <div className="metrics">
            <div><strong>{accepted.length}</strong>Accepted</div>
            <div><strong>{board.items.filter(t=>t.state === 'Blocked').length}</strong>Blocked</div>
            <div><strong>{board.items.filter(t=>t.state === 'Superseded').length}</strong>Superseded</div>
          </div>
          <WorkerStats items={board.items}/>
          {!inbox.length && <p>No open suggestions. Repeated blocked or superseded tasks trigger a review here.</p>}
          {board.inbox.map((i,index) => !i.dismissed && <article key={index}>
            <strong>{i.reason}</strong><p>{i.proposal}</p>
            {!!i.sources?.length && <details><summary>Supporting tasks · {i.sources.length}</summary>
              {board.items.map((task, n) => i.sources?.includes(task.id) && <div key={task.id}>
                <p>#{n + 1} · {task.title}</p><p className="small">{task.scope}</p>
                {task.result && <pre>{task.result}</pre>}
              </div>)}
            </details>}
            <div className="actions"><button disabled={locked} onClick={() => submit('dismiss',{index})}>Dismiss</button>
              <button onClick={() => { write(i.reason + '\n' + i.proposal); show('Discussion') }}>Discuss change</button></div>
          </article>)}
        </>}
      </section>
    </div>
    {manual && <Dialog title="Add task" close={() => create(false)}>
      <form onSubmit={async event => {
        event.preventDefault()
        const fields = Object.fromEntries(new FormData(event.currentTarget).entries())
        if (await submit('plans', { tasks: [{ ...fields, dependsOn: [] }] })) create(false)
      }}>
        <label>Task title<input required name="title" maxLength={180}/></label>
        <label>Scope<textarea required name="scope" maxLength={4000}/></label>
        <label>Acceptance check<textarea required name="acceptance" maxLength={2000}/></label>
        {error && <p role="alert">{error}</p>}
        <button disabled={locked} className="primary">Save draft</button>
      </form>
    </Dialog>}
  </div>
}
