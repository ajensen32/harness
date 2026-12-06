import { useEffect, useState } from 'react'
import {
  CircleCheck,
  TriangleAlert,
  CircleX,
  LoaderCircle,
  Wrench,
  CircleDot,
  GitPullRequest,
  ArrowRight,
  ArrowUpRight
} from 'lucide-react'
import type { BoardData, LiveTurn, Step } from './api'

export const clock = (value: string) =>
  new Date(value).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })

export function Timeline({ steps, live = false }: { steps: Step[]; live?: boolean }) {
  const visible = steps.filter((s) => !['success', 'failure'].includes(s.kind))
  return (
    <ol className="timeline">
      {visible.map((s, i) => {
        const tool = s.kind === 'tool'
        const end =
          tool && steps.find((e) => e.callId === s.callId && ['success', 'failure'].includes(e.kind))
        const running = live && (tool ? !end : i === visible.length - 1)
        const Icon =
          s.kind === 'warning'
            ? TriangleAlert
            : running
              ? LoaderCircle
              : end && end.kind === 'failure'
                ? CircleX
                : tool
                  ? Wrench
                  : CircleCheck
        return (
          <li
            key={i}
            className={
              s.kind === 'warning'
                ? 'fault'
                : running
                  ? 'running'
                  : end && end.kind === 'failure'
                    ? 'fault'
                    : ''
            }
          >
            <Icon size={15} />
            <span>
              {s.text}
              {tool && (
                <small>
                  {end
                    ? end.text + ' · ' + ((Date.parse(end.at) - Date.parse(s.at)) / 1000).toFixed(1) + ' s'
                    : running
                      ? 'Running'
                      : 'No completion reported'}
                </small>
              )}
            </span>
            <time>{clock(s.at)}</time>
          </li>
        )
      })}
    </ol>
  )
}

export function Workflow({
  board,
  turn,
  plan,
  onInspect
}: {
  board: BoardData['board']
  turn?: LiveTurn
  plan: () => void
  onInspect?: (id: string) => void
}) {
  const latest = board.history.findLast((m) => m.steps?.length)
  const tasks = board.items.filter((item) => !['Cancelled', 'Superseded'].includes(item.state))
  const accepted = tasks.filter((item) => item.state === 'Accepted').length
  const [seconds, tick] = useState(0)
  const start = turn?.messages[0]?.at
  useEffect(() => {
    tick(0)
    if (!start) return
    const timer = setInterval(() => tick(Math.floor((Date.now() - Date.parse(start)) / 1000)), 1000)
    return () => clearInterval(timer)
  }, [start])
  return (
    <section className="workflow" aria-label="Workflow">
      <div className="row">
        <h2>Workflow</h2>
        {turn && <span className="live-label">Live · {seconds}s</span>}
      </div>
      {turn ? (
        <>
          <strong>{turn.mode} · Copilot</strong>
          {turn.steps.length ? <Timeline steps={turn.steps} live /> : <p role="status">Starting session…</p>}
        </>
      ) : latest ? (
        <>
          <strong>Last turn · {latest.role}</strong>
          <Timeline steps={latest.steps!} />
        </>
      ) : (
        <p className="small">Session steps and tool calls will appear here as Copilot works.</p>
      )}
      {!!tasks.length && (
        <>
          <h3>Delivery</h3>
          <div className="flow-progress">
            <progress aria-label="Tasks accepted" max={tasks.length} value={accepted} />
            <span>
              {accepted} of {tasks.length} accepted
            </span>
          </div>
          {tasks.map((t) => (
            <button key={t.id} className="work-link" onClick={() => (onInspect ? onInspect(t.id) : plan())}>
              {t.pullNumber ? <GitPullRequest /> : <CircleDot />}
              <span>
                {t.title}
                <small>
                  {t.state}
                  {t.result ? ' · ' + t.result : ''}
                </small>
              </span>
              {onInspect ? <ArrowUpRight aria-label="Open implementation plan" /> : <ArrowRight />}
            </button>
          ))}
        </>
      )}
    </section>
  )
}
