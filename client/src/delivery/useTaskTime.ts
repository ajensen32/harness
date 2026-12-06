import { useEffect, useRef, useState } from 'react'

// Count only short intervals between interactions on the same visible task.
export function useTaskTime(id: string) {
  const key = 'harness-task-time:' + id
  const last = useRef(0)
  const [ms, update] = useState(() => {
    try {
      return Math.max(0, Number(localStorage.getItem(key)) || 0)
    } catch {
      return 0
    }
  })
  useEffect(() => {
    const reset = () => {
      last.current = 0
    }
    window.addEventListener('blur', reset)
    document.addEventListener('visibilitychange', reset)
    return () => {
      window.removeEventListener('blur', reset)
      document.removeEventListener('visibilitychange', reset)
    }
  }, [])
  function record() {
    const now = Date.now()
    if (!document.hasFocus() || document.hidden) {
      last.current = 0
      return
    }
    const delta = now - last.current
    if (delta < 500) return
    last.current = now
    if (delta > 30000) return
    const total = Math.min(6000000000, ms + delta)
    update(total)
    try {
      localStorage.setItem(key, String(total))
    } catch {
      /* Private browsing can disable storage. */
    }
  }
  return { record, estimate: ms > 0 ? Math.ceil(ms / 60000) : null }
}
