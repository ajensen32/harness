import { useEffect, useState, useRef } from 'react'
import { api, type BoardData } from './api'
import './browser.css'

type Step = { action: string; target: string; value: string }
type Frame = {
  url?: string
  image?: string
  text?: string
  events?: string[]
  dialog?: string
  error?: string
  mobile?: boolean
  steps?: Step[]
  saved?: string
}
type Props = {
  state: BoardData
  account: string
  model: string
  refresh: () => Promise<void>
  discuss: (message: string) => void
}

export function BrowserPanel({ state, account, model, refresh, discuss }: Props) {
  const [session] = useState(crypto.randomUUID.bind(crypto))
  const projectId = state.project.id
  const [address, url] = useState('')
  const [frame, display] = useState<Frame>()
  const [goal, describe] = useState('')
  const [itemId, attach] = useState('')
  const [action, choose] = useState('click')
  const [target, select] = useState('')
  const [value, input] = useState('')
  const [error, fail] = useState('')
  const [trace, log] = useState<string[]>([])
  const [steps, plan] = useState<Step[]>([])
  const [index, position] = useState(0)
  const [running, run] = useState(false)
  const [busy, lock] = useState(false)
  const cancel = useRef(false)
  const ctrl = useRef<AbortController | null>(null)
  const started = useRef(false)
  const identity = { projectId, session }
  const blocked = busy || running
  useEffect(
    () => () => {
      cancel.current = true
      ctrl.current?.abort()
      if (started.current) void api('browser', { projectId, session, action: 'stop' }).catch(() => {})
    },
    [projectId, session]
  )

  function record(message: string) {
    log((old) => [new Date().toLocaleTimeString() + ' · ' + message, ...old].slice(0, 60))
  }
  async function send(action: string, target = '', value = '', mobile = !!frame?.mobile) {
    const signal = (ctrl.current = new AbortController()).signal
    lock(true)
    fail('')
    if (action === 'start') started.current = true
    const label = action + (action === 'assert' ? ' · ' + target : '')
    record(label + ' · started')
    try {
      const next = await api<Frame>(
        'browser',
        {
          ...identity,
          action,
          target,
          value,
          mobile,
          itemId: itemId || null,
          ...(action === 'plan' ? { model, account } : {})
        },
        signal
      )
      if (action === 'stop') {
        display(undefined)
        started.current = false
        plan([])
        position(0)
        record('Session closed')
        return false
      }
      if (next.image || next.dialog) display((old) => (next.dialog ? { ...old, dialog: next.dialog } : next))
      if (next.error) throw Error(next.error)
      if (next.dialog) {
        record('Dialog needs attention')
        return false
      }
      if (next.steps) {
        plan(next.steps)
        position(0)
      }
      if (next.saved) await refresh()
      record(next.saved ? 'Screenshot saved in Discussion' : label + ' · complete')
      return true
    } catch (e) {
      if (!signal.aborted) {
        fail((e as Error).message)
        record(label + ' · failed')
      }
      return false
    } finally {
      lock(false)
    }
  }
  async function execute(single = false) {
    cancel.current = false
    run(true)
    try {
      for (let i = index; i < steps.length && !cancel.current; i++) {
        const step = steps[i]
        if (!(await send(step.action, step.target, step.value))) break
        position(i + 1)
        if (single) break
        await new Promise((r) => setTimeout(r, 450))
      }
    } finally {
      run(false)
    }
  }
  const stop = () => {
    cancel.current = true
    ctrl.current?.abort()
    void send('stop')
  }
  return (
    <div className="browser-panel">
      <div className="row">
        <h2>Local browser</h2>
        {(started.current || frame) && <button onClick={stop}>Stop session</button>}
      </div>
      <p className="small">
        Isolated Chromium · One local origin · GET and HEAD only. Use a test site without secrets. Leaving
        this view closes the session.
      </p>
      <div className="browser-tools">
        <input
          type="url"
          placeholder="http://localhost:3000"
          aria-label="Local preview address"
          value={address}
          onChange={(e) => url(e.target.value)}
        />
        <button
          className="primary"
          disabled={blocked || !address || !!frame?.dialog}
          onClick={() => {
            plan([])
            position(0)
            void send(frame ? 'navigate' : 'start', address)
          }}
        >
          {frame ? 'Navigate' : 'Start browser'}
        </button>
      </div>
      {error && <p role="alert">{error}</p>}
      {busy && <p role="status">Working in the browser…</p>}
      {frame && (
        <>
          {frame.dialog ? (
            <div role="alert">
              <p>{frame.dialog}</p>
              <input aria-label="Dialog response" value={value} onChange={(e) => input(e.target.value)} />
              <button disabled={blocked} onClick={() => void send('accept', '', value)}>
                Accept dialog
              </button>
              <button disabled={blocked} onClick={() => void send('dismiss')}>
                Dismiss
              </button>
            </div>
          ) : (
            <>
              <div className="browser-tools">
                <small>{frame.url}</small>
                <button disabled={blocked} onClick={() => void send('read')}>
                  Read page
                </button>
                <button disabled={blocked} onClick={() => void send('resize', '', '', !frame.mobile)}>
                  {frame.mobile ? 'Desktop' : 'Mobile'}
                </button>
              </div>
              {frame.image && (
                <button
                  className="browser-canvas"
                  disabled={blocked}
                  aria-label="Click in preview"
                  onClick={(e) => {
                    const box = e.currentTarget.getBoundingClientRect()
                    void send(
                      'tap',
                      String(Math.floor(((e.clientX - box.left) / box.width) * (frame.mobile ? 390 : 1280))),
                      String(Math.floor(((e.clientY - box.top) / box.height) * (frame.mobile ? 844 : 800)))
                    )
                  }}
                >
                  <img
                    draggable={false}
                    alt="Local page after the latest action"
                    src={'data:image/png;base64,' + frame.image}
                  />
                </button>
              )}
              <details>
                <summary>Page text and controls</summary>
                <pre>{frame.text}</pre>
              </details>
              <details>
                <summary>Console and network · {frame.events?.length || 0}</summary>
                <pre>{frame.events?.join('\n')}</pre>
              </details>
              <details>
                <summary>Manual controls</summary>
                <div className="browser-tools">
                  <select aria-label="Action" value={action} onChange={(e) => choose(e.target.value)}>
                    {['click', 'fill', 'hover', 'drag', 'assert'].map((a) => (
                      <option key={a}>{a}</option>
                    ))}
                  </select>
                  <input
                    aria-label="Target"
                    value={target}
                    placeholder={action === 'assert' ? 'Expected visible text' : 'CSS selector'}
                    onChange={(e) => select(e.target.value)}
                  />
                  {['fill', 'drag'].includes(action) && (
                    <input
                      aria-label="Value"
                      value={value}
                      placeholder={action === 'drag' ? 'Destination selector' : 'Text'}
                      onChange={(e) => input(e.target.value)}
                    />
                  )}
                  <button disabled={blocked || !target} onClick={() => void send(action, target, value)}>
                    Apply action
                  </button>
                </div>
              </details>
              <div className="browser-tools">
                <select aria-label="Attach to" value={itemId} onChange={(e) => attach(e.target.value)}>
                  <option value="">Discussion only</option>
                  {state.board.items.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.title}
                    </option>
                  ))}
                </select>
                <button disabled={blocked} onClick={() => void send('save')}>
                  Save screenshot
                </button>
              </div>
              <label>
                Check with Copilot
                <textarea
                  value={goal}
                  disabled={blocked}
                  placeholder="Click Calculate and check that Total 10 is visible"
                  onChange={(e) => {
                    describe(e.target.value)
                    plan([])
                    position(0)
                  }}
                />
              </label>
              <small>
                Shares visible text and control labels with {model || 'Copilot'} to draft up to eight actions.
                Review before running. Local checks do not replace CI.
              </small>
              <div>
                <button
                  disabled={!goal.trim() || blocked || !model || !account}
                  onClick={() => void send('plan', '', goal)}
                >
                  Draft check
                </button>
              </div>
              {steps.length > 0 && (
                <>
                  <ol>
                    {steps.map((step, i) => (
                      <li key={i} aria-current={running && index === i ? 'step' : undefined}>
                        {i < index ? '✓ ' : ''}
                        {step.action} · <code>{step.target}</code> {step.value}
                      </li>
                    ))}
                  </ol>
                  {index === steps.length ? (
                    <strong role="status">Visible text check passed</strong>
                  ) : running ? (
                    <button
                      onClick={() => {
                        cancel.current = true
                        record('Taking control after current action')
                      }}
                    >
                      Pause and take control
                    </button>
                  ) : (
                    <div className="browser-tools">
                      <button disabled={busy} onClick={() => void execute()}>
                        {index ? 'Resume' : 'Run check'}
                      </button>
                      <button disabled={busy} onClick={() => void execute(true)}>
                        Step
                      </button>
                    </div>
                  )}
                  <button
                    disabled={blocked}
                    onClick={() =>
                      discuss(
                        'Review this local browser check and propose a revision if needed.\n' +
                          goal +
                          '\n' +
                          (error ||
                            (index === steps.length ? 'Expected text appeared.' : 'Check incomplete.'))
                      )
                    }
                  >
                    Discuss result
                  </button>
                </>
              )}
            </>
          )}
        </>
      )}
      {trace.length > 0 && (
        <div>
          <h3>Session activity</h3>
          <ol className="browser-log" aria-live="polite">
            {trace.map((line, i) => (
              <li key={i}>{line}</li>
            ))}
          </ol>
        </div>
      )}
    </div>
  )
}
