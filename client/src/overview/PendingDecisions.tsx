import { useEffect, useState } from 'react'
import { api, type BoardData, type Submit } from '../delivery/api'
import { QuestionForm } from '../delivery/QuestionForm'
import type { Summary } from './Overview'

export function PendingDecisions({ project }: { project: Summary }) {
  const [state, show] = useState<BoardData>()
  const [error, fail] = useState('')
  const [busy, lock] = useState(false)
  useEffect(() => {
    if (!project.questions || busy) return
    const ctrl = new AbortController()
    api<BoardData>(project.id, undefined, ctrl.signal)
      .then((next) => {
        if (!ctrl.signal.aborted) show(next)
      })
      .catch((e) => {
        if (!ctrl.signal.aborted) fail(e.message)
      })
    return () => ctrl.abort()
  }, [project, busy])
  const submit: Submit = async (action, payload) => {
    if (!state || busy) return false
    lock(true)
    fail('')
    try {
      show(await api<BoardData>(action, { ...payload, version: state.version, projectId: project.id }))
      window.dispatchEvent(new Event('harness-update'))
      return true
    } catch (e) {
      fail((e as Error).message)
      return false
    } finally {
      lock(false)
    }
  }
  return (
    <div className="global-questions">
      <a className="event" href={'#' + project.id + '/Inbox'}>
        {project.name} · {project.questions} unanswered
      </a>
      {project.interruptions?.map((msg, i) => (
        <a key={i} className="event" href={'#' + project.id}>
          {msg} · Open request
        </a>
      ))}
      {error && <p role="alert">{error}</p>}
      {state?.board.questions
        .filter((q) => !q.answer)
        .map((q) => (
          <article key={q.id}>
            <QuestionForm
              question={q}
              submit={submit}
              locked={busy}
              invalidates={state.board.items.some((i) => ['Draft', 'Queued'].includes(i.state))}
            />
          </article>
        ))}
    </div>
  )
}
