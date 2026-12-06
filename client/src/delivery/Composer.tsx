import { Dialog } from '../Dialog'
import { Wrench } from 'lucide-react'
import { ToolPicker } from './ToolPicker'
import { useEffect, useRef, useState } from 'react'
import { ArrowUp, Mic, Paperclip, Square, X } from 'lucide-react'
import type { Model, Inventory } from './api'

type Speech = {
  start(): void
  stop(): void
  abort(): void
  lang: string
  onresult: (event: { results: { 0: { 0: { transcript: string } } } }) => void
  onerror: (event: { error: string }) => void
  onend: () => void
}
type Attachment = { name: string; mime: string; data: string }
type Props = {
  skills?: Inventory['skillCards']
  projectId: string
  account: string
  text: string
  write: (value: string) => void
  loadingModels: boolean
  models: Model[]
  model: string
  choose: (value: string) => void
  autonomy: string
  level: (level: string) => void
  busy: string
  stop: () => void
  canSteer: boolean
  steering: boolean
  send: (mode: string, files: Attachment[], effort: string) => Promise<boolean>
}

async function read(file: File): Promise<Attachment> {
  const mime = file.type.startsWith('image/') ? file.type : 'text/plain'
  if (
    file.size > 5 * 1024 * 1024 ||
    !file.size ||
    !['image/png', 'image/jpeg', 'image/webp', 'text/plain'].includes(mime)
  )
    throw Error('Choose nonempty PNG, JPEG, WebP or UTF-8 files up to 5 MB.')
  if (mime === 'text/plain') {
    const text = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer())
    if (text.length > 100000 || text.includes('\\0'))
      throw Error('Choose a UTF-8 text file up to 100,000 characters.')
  }
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve({ name: file.name, mime, data: String(reader.result).split(',')[1] })
    reader.onerror = () => reject(Error('Cannot read ' + file.name))
    reader.readAsDataURL(file)
  })
}

export function Composer({
  skills,
  projectId,
  account,
  text,
  write,
  loadingModels,
  models,
  model,
  choose,
  autonomy,
  level,
  busy,
  stop,
  send,
  canSteer,
  steering
}: Props) {
  const [tools, showTools] = useState(false)
  const mode = 'Auto'
  const [effort, setEffort] = useState('')
  const [files, attach] = useState<Attachment[]>([])
  const [error, fail] = useState('')
  const [recording, listen] = useState(false)
  const [reading, setReading] = useState(false)
  const picker = useRef<HTMLInputElement>(null)
  const speech = useRef<Speech | null>(null)
  const current = useRef(text)
  current.current = text
  useEffect(() => () => speech.current?.abort(), [])
  const selected = models.find((m) => m.id === model)
  const mismatch = files.some((f) => f.mime.startsWith('image/')) && !selected?.vision
  async function add(input: FileList) {
    if (reading || busy) return
    fail('')
    setReading(true)
    try {
      const pending = Array.from(input)
      if (
        files.length + pending.length > 4 ||
        pending.reduce((n, f) => n + f.size, 0) +
          files.reduce((n, f) => n + Math.floor((f.data.length * 3) / 4), 0) >
          5 * 1024 * 1024
      )
        throw Error('Up to four files, 5 MB combined.')
      attach([...files, ...(await Promise.all(pending.map(read)))])
    } catch (e) {
      fail((e as Error).message)
    } finally {
      setReading(false)
    }
  }
  function dictate() {
    if (recording) {
      speech.current?.stop()
      return
    }
    const browser = window as unknown as {
      SpeechRecognition?: new () => Speech
      webkitSpeechRecognition?: new () => Speech
    }
    const Recognition = browser.SpeechRecognition || browser.webkitSpeechRecognition
    if (!Recognition) {
      fail('Dictation is unavailable in this browser. Try Windows voice typing with Win + H.')
      return
    }
    fail('')
    try {
      const mic = new Recognition()
      mic.lang = navigator.language
      mic.onresult = (event) => write((current.current + ' ' + event.results[0][0].transcript).trim())
      mic.onend = () => listen(false)
      mic.onerror = (e) => {
        listen(false)
        fail('Dictation stopped (' + e.error + '). Check microphone access or use Win + H.')
      }
      speech.current = mic
      listen(true)
      mic.start()
    } catch {
      listen(false)
      fail('The microphone could not start.')
    }
  }
  const chatting = busy === 'chat'
  const disabled =
    (chatting ? !canSteer : !!busy || !selected || mismatch) || recording || reading || !text.trim()
  async function submit() {
    if (disabled) return
    fail('')
    if (chatting) {
      await send(mode, [], effort)
      return
    }
    const sent = files
    attach([])
    if (!(await send(mode, sent, effort))) attach(sent)
  }
  return (
    <>
      <div
        className="composer"
        onDragOver={(e) => e.preventDefault()}
        onDrop={(e) => {
          e.preventDefault()
          void add(e.dataTransfer.files)
        }}
      >
        {files.length > 0 && (
          <div className="actions wrap">
            {files.map((f, i) => (
              <button
                key={i}
                disabled={!!busy}
                onClick={() => attach(files.filter((_, j) => i !== j))}
                aria-label={'Remove ' + f.name}
              >
                {f.mime.startsWith('image/') && <img alt="" src={'data:' + f.mime + ';base64,' + f.data} />}
                {f.name}
                <X />
              </button>
            ))}
          </div>
        )}
        <textarea
          aria-label="Project message"
          maxLength={60000}
          value={text}
          disabled={!!busy && !chatting}
          placeholder={
            chatting
              ? 'Add context to the current turn…'
              : 'Describe a change, paste a ticket, or drop a file…'
          }
          onPaste={(e) => {
            if (e.clipboardData.files.length) {
              e.preventDefault()
              void add(e.clipboardData.files)
            }
          }}
          onKeyDown={(e) => {
            if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
              e.preventDefault()
              void submit()
            }
          }}
          onChange={(e) => write(e.target.value)}
        />
        <div className="actions controls">
          <input
            hidden
            type="file"
            multiple
            ref={picker}
            aria-label="Choose files"
            onChange={(e) => {
              if (e.target.files) void add(e.target.files)
              e.target.value = ''
            }}
          />
          <button
            className="icon"
            aria-label="Attach files and images"
            title="Add text, code or images"
            disabled={reading || !!busy}
            onClick={() => picker.current?.click()}
          >
            <Paperclip />
          </button>
          <button
            className="icon"
            disabled={!!busy && !chatting}
            aria-pressed={recording}
            aria-label={recording ? 'Stop dictation' : 'Dictate'}
            title="Use browser speech recognition. Audio may be processed by the browser provider."
            onClick={dictate}
          >
            {recording ? <Square /> : <Mic />}
          </button>
          <button
            className="icon"
            aria-label="Configure tools"
            title="Configure tools"
            disabled={!!busy}
            onClick={() => showTools(true)}
          >
            <Wrench />
          </button>
          {tools && (
            <Dialog title="Configure tools" close={() => showTools(false)}>
              <ToolPicker
                key={projectId + account}
                skills={skills}
                projectId={projectId}
                account={account}
                disabled={!!busy}
              />
            </Dialog>
          )}
          <select
            disabled={!!busy || !models.length}
            aria-label="Model"
            value={model}
            onChange={(e) => {
              choose(e.target.value)
              setEffort('')
            }}
          >
            {!models.length && (
              <option value="">{loadingModels ? 'Loading models…' : 'No model available'}</option>
            )}
            {models.map((m) => (
              <option key={m.id} value={m.id}>
                {m.name}
                {m.vision ? ' · vision' : ''}
                {m.rate != null ? ' · ' + m.rate + '×' : ''}
              </option>
            ))}
          </select>
          {!!selected?.efforts?.length && (
            <select
              disabled={!!busy}
              aria-label="Reasoning effort"
              value={effort}
              onChange={(e) => setEffort(e.target.value)}
            >
              <option value="">Default effort</option>
              {selected.efforts.map((e) => (
                <option key={e}>{e}</option>
              ))}
            </select>
          )}
          <label className="proxy-switch" title="Delegate workflow decisions within project authority">
            <input
              type="checkbox"
              role="switch"
              aria-label="Workflow autonomy"
              disabled={!!busy}
              checked={autonomy === 'Delegated'}
              onChange={(e) => level(e.target.checked ? 'Delegated' : 'Supervised')}
            />{' '}
            Autonomy
          </label>
          {busy === 'chat' ? (
            <>
              <button className="stop" aria-label="Stop turn" onClick={stop}>
                <Square />
                Stop
              </button>
              <button className="primary steer" disabled={disabled} onClick={submit}>
                {steering ? 'Sending…' : 'Add context'}
              </button>
            </>
          ) : (
            <button className="primary send" disabled={disabled} aria-label="Ask agent" onClick={submit}>
              <ArrowUp />
            </button>
          )}
        </div>
      </div>
      {recording && <p role="status">Listening…</p>}
      {(error || mismatch) && <p role="alert">{error || 'Choose a vision model or remove the image.'}</p>}
      <div className="row footnote">
        <span>
          {chatting
            ? 'Send a note to this Copilot turn. Cloud approvals stay unchanged.'
            : files.length
              ? 'Attachments go to Copilot for this turn only.'
              : 'Enter to send · Shift + Enter for a new line'}
        </span>
        <button
          className="subtle"
          disabled={!!busy || !text.trim() || text.length > 2000 || !!files.length}
          onClick={() => send('Decision', [], '')}
        >
          Save decision
        </button>
      </div>
    </>
  )
}
