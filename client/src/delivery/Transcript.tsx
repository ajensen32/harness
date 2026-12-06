import { useLayoutEffect, useRef, useState } from 'react'
import { ArrowDown, ArrowRight, LoaderCircle } from 'lucide-react'
import { Markdown } from './Markdown'
import { Timeline, clock } from './Workflow'
import type { LiveTurn, Message } from './api'

export function Transcript({
  history,
  turn,
  plan,
  visible
}: {
  visible: boolean
  history: Message[]
  turn?: LiveTurn
  plan: () => void
}) {
  const list = useRef<HTMLDivElement>(null)
  const follow = useRef(true)
  const [away, setAway] = useState(false)
  const messages = history.filter((m) => m.role !== 'Settings').concat(turn?.messages || [])
  const last = turn?.steps.at(-1)
  const started = turn?.messages[0]?.at
  useLayoutEffect(() => {
    if (started) {
      follow.current = true
      setAway(false)
    }
  }, [started])
  useLayoutEffect(() => {
    if (visible && list.current && follow.current) list.current.scrollTop = list.current.scrollHeight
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
              Describe a change, paste a ticket or ask a question. Choose Plan when you’re ready to review
              files and tests.
            </p>
          </div>
        )}
        {messages.map((m, i) => (
          <article key={m.at + '-' + i} className={m.role === 'You' ? 'mine' : 'reply'}>
            <div className="byline">
              <strong>{m.role}</strong>
              <time>{clock(m.at)}</time>
            </div>
            {m.role === 'You' ? <p>{m.text}</p> : <Markdown text={m.text} />}
            {m.role === 'Planner' && (
              <button className="plan-link" onClick={plan}>
                Review work plan <ArrowRight />
              </button>
            )}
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
                    ? 'Responding…'
                    : last?.text || 'Sending…'}
              </span>
            </div>
            {turn.answer && <Markdown text={turn.answer} />}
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
