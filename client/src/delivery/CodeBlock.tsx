import { useEffect, useState } from 'react'
import { Copy, Download, Maximize2, Minimize2 } from 'lucide-react'

export function CodeBlock({ text, language = 'text' }: { text: string; language?: string }) {
  const [expanded, expand] = useState(false)
  const [status, set] = useState('')
  const [html, highlight] = useState('')
  useEffect(() => {
    let current = true
    highlight('')
    if (language !== 'text' && text.length < 60000)
      void import('highlight.js/lib/common')
        .then(({ default: hl }) => {
          if (current && hl.getLanguage(language))
            highlight(hl.highlight(text, { language, ignoreIllegals: true }).value)
        })
        .catch(() => {})
    return () => {
      current = false
    }
  }, [text, language])
  return (
    <div className="code-block">
      <div className="code-actions">
        <strong>{language}</strong>
        <span role="status">{status}</span>
        {text.split('\n').length > 16 && (
          <button aria-label={expanded ? 'Collapse code' : 'Expand code'} onClick={() => expand(!expanded)}>
            {expanded ? <Minimize2 /> : <Maximize2 />}
          </button>
        )}
        <button
          aria-label="Download code"
          onClick={() => {
            const url = URL.createObjectURL(new Blob([text], { type: 'text/plain' }))
            const a = document.createElement('a')
            a.href = url
            a.download = 'snippet-' + language.replace(/[^a-z0-9-]/gi, '') + '.txt'
            a.click()
            setTimeout(() => URL.revokeObjectURL(url), 1000)
          }}
        >
          <Download />
        </button>
        <button
          aria-label="Copy code"
          onClick={async () => {
            try {
              await navigator.clipboard.writeText(text)
              set('Copied')
            } catch {
              set('Select code to copy')
            }
            setTimeout(() => set(''), 2000)
          }}
        >
          <Copy />
        </button>
      </div>
      <pre tabIndex={0} style={{ maxHeight: expanded ? 'none' : '22rem' }}>
        {html ? <code dangerouslySetInnerHTML={{ __html: html }} /> : <code>{text}</code>}
      </pre>
    </div>
  )
}
