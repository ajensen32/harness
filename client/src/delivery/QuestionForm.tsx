import { useState } from 'react'
import { CheckCircle2 } from 'lucide-react'
import type { Question, Submit } from './api'
import { Markdown } from './Markdown'

export function QuestionForm({
  question: q,
  submit,
  locked,
  invalidates
}: {
  question: Question
  submit: Submit
  locked: boolean
  invalidates: boolean
}) {
  const [selected, choose] = useState<string[]>([])
  const [custom, enable] = useState(false)
  const [other, edit] = useState('')
  const [value, set] = useState('')
  const [note, write] = useState('')
  const clarify = async (action: string) => {
    if (await submit('clarify', { questionId: q.id, action, note })) write('')
  }
  const multiple = q.kind === 'multiple'
  const list = !!q.options?.length
  const ready = list ? (selected.length > 0 || custom) && (!custom || !!other.trim()) : !!value.trim()
  if (q.answer)
    return (
      <div className="answered">
        <CheckCircle2 size={16} />
        <div>
          <strong>{q.text}</strong>
          <p>
            {q.answer}
            {q.automatic ? ' · Handled automatically' : ''}
          </p>
          {q.automatic && q.requestId && (
            <button disabled={locked} onClick={() => clarify('reopen')}>
              Change proxy answer
            </button>
          )}
        </div>
      </div>
    )
  return (
    <form
      className="question-form"
      onSubmit={async (event) => {
        event.preventDefault()
        if (!ready || locked) return
        if (
          invalidates &&
          !q.requestId &&
          !confirm('This decision supersedes existing drafts and queued work. Save it?')
        )
          return
        await submit('decisions', {
          questionId: q.id,
          text: value,
          selections: selected,
          other: custom ? other : undefined
        })
      }}
    >
      <fieldset disabled={locked}>
        <legend>{q.text}</legend>
        {q.requestId && (
          <>
            <p className="small">
              {q.deferred ? 'Deferred · ' : ''}
              {q.category} decision · revision {q.version ?? 1}
            </p>
            {q.context && <p className="decision-context">{q.context}</p>}
            {(q.why || q.impact) && (
              <details className="decision-effects">
                <summary>Why this matters</summary>
                {q.why && <p className="decision-context">{q.why}</p>}
                {q.impact && (
                  <p className="decision-context">
                    <strong>Affected work</strong> · {q.impact}
                  </p>
                )}
              </details>
            )}
            {q.proxyNote && (
              <p className="clarification">
                <b>Developer proxy</b> · {q.proxyNote}
              </p>
            )}
            {q.clarifications?.map((answer, i) => (
              <div className="clarification" key={i}>
                <Markdown text={answer} />
              </div>
            ))}
            <details>
              <summary>Ask for clarification</summary>
              <textarea
                aria-label="Clarification request"
                value={note}
                maxLength={1500}
                onChange={(e) => write(e.target.value)}
                placeholder="What should Copilot explain or check?"
              />
              <div className="actions">
                <button type="button" onClick={() => clarify('explain')}>
                  Explain with an example
                </button>
                <button type="button" onClick={() => clarify('verify')}>
                  Verify against sources
                </button>
              </div>
            </details>
          </>
        )}
        {q.recommendation && (
          <div className="recommendation">
            <strong>Copilot recommends</strong>
            <Markdown text={q.recommendation} />
          </div>
        )}
        {list ? (
          <>
            <small>{multiple ? 'Select all that apply' : 'Choose one'}</small>
            <div className="answers">
              {q.options?.map((item) => (
                <label key={item}>
                  <input
                    name={q.id}
                    type={multiple ? 'checkbox' : 'radio'}
                    checked={selected.includes(item)}
                    onChange={(e) => {
                      if (!multiple) {
                        choose([item])
                        enable(false)
                      } else
                        choose(e.target.checked ? [...selected, item] : selected.filter((v) => v !== item))
                    }}
                  />
                  {item}
                </label>
              ))}
              {q.allowOther && (
                <label>
                  <input
                    name={q.id}
                    type={multiple ? 'checkbox' : 'radio'}
                    checked={custom}
                    onChange={(e) => {
                      if (!multiple) choose([])
                      enable(e.target.checked)
                    }}
                  />
                  Other
                </label>
              )}
            </div>
            {custom && (
              <input
                autoFocus
                aria-label="Other answer"
                maxLength={1000}
                value={other}
                onChange={(e) => edit(e.target.value)}
                required
              />
            )}
          </>
        ) : q.kind === 'number' || q.kind === 'date' ? (
          <input
            aria-label={q.text}
            type={q.kind}
            step={q.kind === 'number' ? 'any' : undefined}
            required
            value={value}
            onChange={(e) => set(e.target.value)}
          />
        ) : (
          <textarea
            aria-label="Answer"
            placeholder="Your answer"
            required
            maxLength={2000}
            value={value}
            onChange={(e) => set(e.target.value)}
          />
        )}
        <div className="actions">
          <button className="primary" disabled={!ready}>
            Save answer as decision
          </button>
          {q.requestId && (
            <button type="button" onClick={() => clarify(q.deferred ? 'resume' : 'defer')}>
              {q.deferred ? 'Resume decision' : 'Decide later'}
            </button>
          )}
        </div>
      </fieldset>
    </form>
  )
}
