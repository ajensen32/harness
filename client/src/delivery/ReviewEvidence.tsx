import { CodeBlock } from './CodeBlock'
import { Markdown } from './Markdown'
import type { Item } from './api'

export function safeReview(value: string) {
  return value.startsWith('### Static review\n') && !/<\/?(?:function|tool|invoke)/i.test(value)
    ? value
    : 'Older review hidden because its execution claims cannot be verified. Run an independent review for a fresh assessment.'
}
export function ReviewEvidence({ item }: { item: Item }) {
  return (
    <>
      {(item.result || item.evidence || item.review) && (
        <section>
          <strong>{item.verified ? 'Verification complete' : 'Verification incomplete'}</strong>
          {item.result && <p>{item.result}</p>}
          {item.evidence && (
            <details>
              <summary>Verification evidence</summary>
              <CodeBlock text={item.evidence} language="diff" />
            </details>
          )}
        </section>
      )}
      {item.review && (
        <section>
          <strong>Independent review</strong>
          <p className="small">
            Advisory analysis only. Execution results come from the verification evidence above.
          </p>
          <Markdown text={safeReview(item.review)} />
        </section>
      )}
    </>
  )
}
