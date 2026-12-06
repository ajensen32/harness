import { chromium } from 'playwright'
import { createInterface } from 'node:readline'

const config = { headless: true, chromiumSandbox: true, timeout: 9000 }
const browser = await chromium.launch(config).catch(() => chromium.launch({ ...config, channel: 'msedge' }))
const context = await browser.newContext({ acceptDownloads: false, serviceWorkers: 'block' })
let origin,
  dialog,
  mobile = false,
  idle
const events = []
const log = (s) => {
  events.push(s.slice(0, 240))
  if (events.length > 32) events.shift()
}
const page = await context.newPage()
page.setDefaultTimeout(3800)
context.on('page', (p) => {
  if (p !== page) void p.close().catch(() => {})
})
page.on('dialog', (d) => {
  dialog = d
})
page.on('console', (m) => log(m.type() + ' · ' + m.text()))
page.on('pageerror', () => log('Page error'))
page.on('response', (r) => log(r.status() + ' · ' + r.request().method() + ' ' + new URL(r.url()).pathname))
await context.routeWebSocket('**/*', (socket) => socket.close())
await context.route('**/*', async (route) => {
  const request = route.request(),
    url = new URL(request.url())
  if (url.origin !== origin || url.password || url.username || !['GET', 'HEAD'].includes(request.method())) {
    log('Blocked · ' + request.method() + ' ' + url.origin)
    return route.abort()
  }
  // Never let a same-origin HTTP redirect escape routing.
  try {
    const response = await route.fetch({ maxRedirects: 0, timeout: 4500 })
    if (response.status() >= 300 && response.status() < 400 && response.status() !== 304) {
      log('Blocked redirect')
      return route.abort()
    }
    return route.fulfill({ response })
  } catch {
    await route.abort().catch(() => {})
  }
})
const locate = (selector) => page.locator('css=' + selector)
const snapshot = async () =>
  page.evaluate(() => {
    const controls = [
      ...document.querySelectorAll('a,button,select,textarea,input,[role=button],[draggable=true]')
    ]
      .slice(0, 50)
      .map((el) => {
        let q = '',
          node = el
        while (node && node !== document.body) {
          if (node.id) {
            q = '#' + CSS.escape(node.id) + q
            break
          }
          const n = [...node.parentElement.children].indexOf(node) + 1
          q = '>' + node.localName + ':nth-child(' + n + ')' + q
          node = node.parentElement
        }
        return [
          (q.startsWith('>') ? 'body' : '') + q,
          el.getAttribute('aria-label') || el.placeholder || el.textContent.slice(0, 80),
          el.type
        ].join(' ')
      })
    return (
      'Controls\n' +
      controls.join('\n').slice(0, 4000) +
      '\nPage text\n' +
      document.body.innerText.slice(0, 6000)
    )
  })
async function run({ action, target, value, mobile: small }) {
  if (dialog && action !== 'accept' && action !== 'dismiss') return
  if (action === 'start' || action === 'resize') {
    mobile = small
    await page.setViewportSize(small ? { width: 390, height: 844 } : { width: 1280, height: 800 })
  }
  if (action === 'start' || action === 'navigate') {
    const url = new URL(target)
    if (
      !['localhost', '127.0.0.1', '[::1]'].includes(url.hostname) ||
      !['http:', 'https:'].includes(url.protocol) ||
      Number(url.port) < 1024 ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      (origin && origin !== url.origin)
    )
      throw Error()
    origin = url.origin
    const response = await page.goto(url.href, { waitUntil: 'domcontentloaded', timeout: 8500 })
    if (!response?.ok()) throw Error()
  } else if (action === 'tap') await page.mouse.click(Number(target), Number(value))
  else if (action === 'fill') {
    const field = locate(target)
    if (await field.evaluate((el) => el.type === 'password' || el.type === 'file')) throw Error()
    await field.fill(value)
  } else if (action === 'click') await locate(target).click()
  else if (action === 'hover') await locate(target).hover()
  else if (action === 'drag') await locate(target).dragTo(locate(value))
  else if (action === 'assert') {
    if (!target?.trim() || !(await page.locator('body').innerText()).includes(target)) throw Error()
  } else if (action === 'accept' || action === 'dismiss') {
    const d = dialog
    dialog = null
    if (action === 'accept') await d.accept(value || undefined)
    else await d.dismiss()
  } else if (!['read', 'resize'].includes(action)) throw Error()
}
async function close() {
  await browser.close()
  process.exit(0)
}
const reader = createInterface({ input: process.stdin })
for await (const line of reader) {
  clearTimeout(idle)
  let error
  const input = JSON.parse(line)
  try {
    let listener
    const opened = new Promise((resolve) => {
      listener = resolve
      page.once('dialog', listener)
    })
    try {
      await Promise.race([run(input), opened])
    } finally {
      page.off('dialog', listener)
    }
    if (!dialog) await page.waitForTimeout(90)
  } catch {
    error =
      input.action === 'assert'
        ? 'Expected text was not visible.'
        : 'Action failed. Check the address, target, or preview restrictions.'
  }
  try {
    if (dialog)
      console.log(JSON.stringify({ dialog: dialog.message().slice(0, 500) || dialog.type(), events, mobile }))
    else {
      if (new URL(page.url()).origin !== origin) throw Error()
      const text = await snapshot()
      const png = await page.screenshot({ timeout: 4000, animations: 'disabled' })
      if (png.length > 5000000) throw Error()
      console.log(
        JSON.stringify({
          url: origin + new URL(page.url()).pathname,
          image: png.toString('base64'),
          mobile,
          text,
          events,
          error
        })
      )
    }
  } catch {
    console.log(JSON.stringify({ error: 'Preview unavailable. Check that the local page is running.' }))
  }
  idle = setTimeout(close, 300000)
}
await close()
