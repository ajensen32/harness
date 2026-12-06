import ReactMarkdown from 'react-markdown'
import remarkGfm from 'remark-gfm'
import { isValidElement } from 'react'
import { CodeBlock } from './CodeBlock'

export function Markdown({ text }: { text: string }) {
  return (
    <div className="markdown">
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        skipHtml
        components={{
          pre: ({ children }) =>
            isValidElement<{ children: string; className?: string }>(children) ? (
              <CodeBlock
                text={String(children.props.children)}
                language={children.props.className?.replace(/^language-/, '')}
              />
            ) : (
              <pre>{children}</pre>
            ),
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
