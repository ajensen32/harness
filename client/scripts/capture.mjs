import { chromium } from 'playwright'
import { readFileSync } from 'node:fs'

// No desktop profile, credentials or local filesystem URLs. PR HTML is served from memory offline.
const { html, url, mobile } = JSON.parse(readFileSync(0, 'utf8'))
const preview = new URL(html ? 'https://preview.invalid/' : url)
if (
  !html &&
  (!['http:', 'https:'].includes(preview.protocol) ||
    !['127.0.0.1', 'localhost', '[::1]'].includes(preview.hostname) ||
    Number(preview.port) < 1024 ||
    preview.username ||
    preview.password ||
    preview.search ||
    preview.hash)
)
  throw Error('Invalid preview')
const launch = { headless: true, timeout: 10000, chromiumSandbox: true }
const browser = await chromium.launch(launch).catch(() => chromium.launch({ ...launch, channel: 'msedge' }))
try {
  const context = await browser.newContext({
    viewport: mobile ? { width: 390, height: 844 } : { width: 1440, height: 960 },
    serviceWorkers: 'block',
    acceptDownloads: false,
    reducedMotion: 'reduce',
    offline: !!html
  })
  await context.routeWebSocket('**/*', (ws) => ws.close())
  await context.route('**/*', async (route) => {
    const request = route.request()
    const target = new URL(request.url())
    if (request.method() !== 'GET' || target.origin !== preview.origin || request.redirectedFrom())
      return route.abort()
    if (html) {
      if (request.url() !== preview.href || !request.isNavigationRequest()) return route.abort()
      return route.fulfill({
        contentType: 'text/html; charset=utf-8',
        body: html,
        headers: {
          'Content-Security-Policy':
            "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; font-src data:; form-action 'none'; base-uri 'none'; sandbox allow-scripts"
        }
      })
    }
    // Do not let the browser follow a loopback redirect to a different host.
    try {
      const response = await route.fetch({ maxRedirects: 0, timeout: 8000 })
      if (response.status() >= 300 && response.status() < 400) return route.abort()
      return route.fulfill({ response })
    } catch {
      return route.abort()
    }
  })
  const page = await context.newPage()
  page.setDefaultTimeout(12000)
  const response = await page.goto(preview.href, { waitUntil: 'load' })
  if (!response?.ok() || new URL(page.url()).origin !== preview.origin) throw Error('Preview did not load')
  if (!html) await page.waitForLoadState('networkidle', { timeout: 2500 }).catch(() => {})
  await page.evaluate(() => document.fonts.ready)
  const png = await page.screenshot({ type: 'png', animations: 'disabled', timeout: 6000 })
  if (png.length > 5 * 1024 * 1024) throw Error('Image too large')
  process.stdout.write(png.toString('base64'))
} finally {
  await browser.close()
}
