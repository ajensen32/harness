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
            {q.automatic ? ' · Reused decision' : ''}
          </p>
        </div>
      </div>
    )
  return (
    <form
      className="question-form"
      onSubmit={async (event) => {
        event.preventDefault()
        if (!ready || locked) return
        if (invalidates && !confirm('This decision supersedes existing drafts and queued work. Save it?'))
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
        <button className="primary" disabled={!ready}>
          Save answer as decision
        </button>
      </fieldset>
    </form>
  )
}
