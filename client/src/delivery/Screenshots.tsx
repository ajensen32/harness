import { useState } from 'react'
import { Camera, Download, Monitor, Smartphone } from 'lucide-react'
import { Dialog } from '../Dialog'
import { imageUrl, type Screenshot, type Submit } from './api'

type Controls = { submit: Submit; locked: boolean }
export function CaptureButtons({
  submit,
  locked,
  url,
  file,
  itemId,
  head
}: { url?: string; file?: string; itemId?: string; head?: string } & Controls) {
  const take = (mobile: boolean) => submit('screenshots', { confirm: true, mobile, url, file, itemId, head })
  return (
    <div className="captures">
      <small>
        {url || file}
        {head ? ' · ' + head.slice(0, 9) : ''}
      </small>
      <div>
        <button type="button" disabled={locked || (!file && !url)} onClick={() => take(false)}>
          <Monitor />
          Capture desktop
        </button>
        <button type="button" disabled={locked || (!file && !url)} onClick={() => take(true)}>
          <Smartphone />
          Capture mobile
        </button>
      </div>
    </div>
  )
}

export function PreviewCapture({ submit, locked }: Controls) {
  const [open, toggle] = useState(false)
  const [url, write] = useState('')
  const [failure, fail] = useState(false)
  return (
    <>
      <button
        aria-label="Capture local screenshot"
        title="Capture local screenshot"
        className="icon"
        disabled={locked}
        onClick={() => toggle(true)}
      >
        <Camera />
      </button>
      {open && (
        <Dialog title="Capture local preview" close={() => toggle(false)}>
          <label>
            Local preview URL
            <input
              type="url"
              placeholder="http://localhost:3000/"
              value={url}
              onChange={(e) => write(e.target.value)}
            />
          </label>
          <p>
            Use a running local web app on a port above 1023, without query parameters. The browser opens a
            fresh session and saves a PNG on this machine.
          </p>
          <CaptureButtons
            url={url.trim()}
            locked={locked}
            submit={async (action, payload) => {
              const ok = await submit(action, payload)
              fail(!ok)
              if (ok) toggle(false)
              return ok
            }}
          />
          {failure && (
            <p role="alert">Capture failed. Check the address and the local browser installation.</p>
          )}
        </Dialog>
      )}
    </>
  )
}

export function ScreenshotView({ projectId, image }: { projectId: string; image: Screenshot }) {
  const [failed, fail] = useState(false)
  const src = imageUrl(projectId, image.id)
  const label = (image.mobile ? 'Mobile' : 'Desktop') + ' preview · ' + image.source
  return (
    <figure className="screenshot">
      {failed ? (
        <p role="alert">This screenshot is unavailable on this computer.</p>
      ) : (
        <a href={src} target="_blank" rel="noreferrer" title="Open full size">
          <img src={src} loading="lazy" alt={label} onError={() => fail(true)} />
        </a>
      )}
      <figcaption>
        {label}
        {image.head ? ' · ' + image.head.slice(0, 9) : ''}
        {!failed && (
          <a href={src} download={'harness-' + image.id + '.png'}>
            <Download size={14} />
            Download PNG
          </a>
        )}
      </figcaption>
    </figure>
  )
}
