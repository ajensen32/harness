import { CaptureButtons, ScreenshotView } from './Screenshots'
import type { Submit } from './api'
import { useLayoutEffect, useRef, useState } from 'react'
import { ArrowDown, ArrowRight, LoaderCircle, Bot } from 'lucide-react'
import { Markdown } from './Markdown'
import { Timeline, clock } from './Workflow'
import type { LiveTurn, Message } from './api'

export function Transcript({
  history,
  renderQuestion,
  projectId,
  submit,
  locked,
  turn,
  plan,
  visible
}: {
  visible: boolean
  history: Message[]
  projectId: string
  submit: Submit
  locked: boolean
  renderQuestion: (id: string) => React.ReactNode
  turn?: LiveTurn
  plan: (requestId?: string) => void
}) {
  const list = useRef<HTMLDivElement>(null)
  const follow = useRef(true)
  const [away, setAway] = useState(false)
  const messages = history.filter((m) => m.role !== 'Settings').concat(turn?.messages || [])
  const partial = turn?.answer.trimStart().toUpperCase() || ''
  const structured = [
    'QUESTION:',
    'SCREENSHOT:',
    'PLAN:',
    'AMEND:',
    'CLARIFY:',
    'RESOLVE:',
    '```JSON',
    '{"SUMMARY"'
  ].some((tag) => tag.startsWith(partial) || partial.startsWith(tag))
  const last = turn?.steps.at(-1)
  const started = turn?.messages[0]?.at
  useLayoutEffect(() => {
    if (started) {
      follow.current = true
      setAway(false)
    }
  }, [started])
  useLayoutEffect(() => {
    const log = list.current
    if (!visible || !log || !follow.current) return
    const firstField = log.querySelector('article:last-of-type .question-form')
    if (firstField && !turn) {
      log.scrollTop += firstField.getBoundingClientRect().top - log.getBoundingClientRect().top - 8
    } else log.scrollTop = log.scrollHeight
  }, [turn, history, visible])
  return (
    <div className="transcript">
      <div
        role="log"
        aria-label="Conversation"
        aria-live="off"
        ref={list}
        className="history"
        onScroll={(e) => {
          const el = e.currentTarget
          follow.current = el.scrollHeight - el.clientHeight - el.scrollTop < 65
          setAway(!follow.current)
        }}
      >
        {!messages.length && (
          <div className="starter">
            <h2>What are we working on?</h2>
            <p>
              Describe a change, paste a ticket or ask a question. Copilot will answer, ask for a decision or
              prepare a plan with files and tests.
            </p>
          </div>
        )}
        {messages.map((m, i) => (
          <article key={m.at + '-' + i} className={m.role === 'You' ? 'mine' : 'reply'}>
            <div className="byline">
              {m.role === 'Copilot' && <Bot size={17} />}
              <strong>{m.role}</strong>
              <time>{clock(m.at)}</time>
            </div>
            {m.screenshot ? (
              <ScreenshotView image={m.screenshot} projectId={projectId} />
            ) : m.role === 'You' ? (
              <p>{m.text}</p>
            ) : (
              <Markdown text={m.text} />
            )}
            {m.captureUrl && <CaptureButtons url={m.captureUrl} {...{ submit, locked }} />}
            {m.questionIds?.map(renderQuestion)}
            {m.role === 'Planner' && (
              <button className="plan-link" onClick={() => plan(m.requestId)}>
                Review work plan <ArrowRight />
              </button>
            )}
            {m.steps
              ?.filter((s) => s.kind === 'warning')
              .map((s, i) => (
                <p key={i} className="connection-warning">
                  {s.text}
                </p>
              ))}
            {!!m.steps?.length && (
              <details>
                <summary>
                  {m.steps.filter((s) => s.kind === 'tool').length === 1
                    ? '1 tool call'
                    : m.steps.filter((s) => s.kind === 'tool').length + ' tool calls'}{' '}
                  · {m.model} · View steps
                </summary>
                <Timeline steps={m.steps} />
              </details>
            )}
          </article>
        ))}
        {turn && (
          <article className="reply current">
            <div className="byline">
              <strong>Copilot</strong>
              <LoaderCircle className="spin" size={15} />
              <span role="status">
                {last?.kind === 'tool'
                  ? 'Running ' + last.text
                  : turn.answer
                    ? structured
                      ? 'Preparing a response…'
                      : 'Responding…'
                    : last?.text || 'Sending…'}
              </span>
            </div>
            {turn.steps
              .filter((s) => s.kind === 'warning')
              .map((s, i) => (
                <p key={i} className="connection-warning">
                  {s.text}
                </p>
              ))}
            {turn.answer && !structured && <Markdown text={turn.answer} />}
          </article>
        )}
      </div>
      {away && (
        <button
          className="jump"
          onClick={() => {
            follow.current = true
            list.current?.scrollTo({ top: list.current.scrollHeight })
          }}
        >
          <ArrowDown /> Latest
        </button>
      )}
    </div>
  )
}
