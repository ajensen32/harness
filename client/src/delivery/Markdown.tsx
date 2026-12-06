import ReactMarkdown from 'react-markdown'
import remarkGfm from 'remark-gfm'
import { useState, type ComponentPropsWithoutRef } from 'react'
import { Copy, Check } from 'lucide-react'

function CodeBlock({ children }: ComponentPropsWithoutRef<'pre'>) {
  const [status, set] = useState('')
  return (
    <div className="code-block">
      <button
        className="icon"
        aria-label="Copy code"
        onClick={async (e) => {
          const code = e.currentTarget.nextElementSibling?.textContent || ''
          try {
            await navigator.clipboard.writeText(code)
            set('Copied')
          } catch {
            set('Select code to copy')
          }
          setTimeout(() => set(''), 2000)
        }}
      >
        {status === 'Copied' ? <Check /> : <Copy />}
        {status}
      </button>
      <pre>{children}</pre>
    </div>
  )
}

export function Markdown({ text }: { text: string }) {
  return (
    <div className="markdown">
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        skipHtml
        components={{
          pre: CodeBlock,
          img: ({ alt }) => <span>{alt || 'Image omitted'}</span>,
          a: ({ href, children }) =>
            href && /^https?:\/\//i.test(href) ? (
              <a href={href} target="_blank" rel="noopener noreferrer">
                {children}
              </a>
            ) : (
              <span>{children}</span>
            ),
          table: ({ children }) => (
            <div className="table-scroll">
              <table>{children}</table>
            </div>
          )
        }}
      >
        {text}
      </ReactMarkdown>
    </div>
  )
}
