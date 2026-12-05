import { useEffect, useRef, type ReactNode } from 'react'
import { X } from 'lucide-react'

export function Dialog({ title, close, children }: { title: string; close: () => void; children: ReactNode }) {
  const dialog = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const node = dialog.current!
    node.showModal()
    return () => node.close()
  }, [])
  return <dialog ref={dialog} aria-labelledby="dialog-title" onCancel={close}>
    <div className="row">
      <h2 id="dialog-title">{title}</h2>
      <button className="icon" aria-label="Close" onClick={close}><X/></button>
    </div>
    {children}
  </dialog>
}
