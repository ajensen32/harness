// Run against a disposable, authenticated desktop host. Opt in to one small Copilot call.
import { chromium, expect } from '@playwright/test'
import { createServer } from 'node:http'
import assert from 'node:assert/strict'
const host = process.env.HARNESS_DESKTOP_TEST
assert.match(host || '', /^http:\/\/127\.0\.0\.1:\d+$/)
let writes = 0,
  escaped = 0
const other = createServer((req, res) => {
  escaped++
  res.end()
})
await new Promise((resolve) => other.listen(0, '127.0.0.1', resolve))
const fixture = createServer((req, res) => {
  if (req.method !== 'GET') writes++
  if (req.url === '/redirect') {
    res.writeHead(302, { location: 'http://127.0.0.1:' + other.address().port + '/escape' })
    res.end()
    return
  }
  res.setHeader('Content-Type', 'text/html')
  res.end(
    '<input id="input" placeholder="Name"><button id="go" onclick="document.querySelector(\'output\').textContent=\'Hello \'+document.querySelector(\'input\').value">Greet</button><button id="alert" onclick="alert(\'Accept?\')">Dialog</button><output>Ready</output><script>console.log("fixture");fetch("/write",{method:"POST"}).catch(()=>{});fetch("/redirect").catch(()=>{})</script>'
  )
})
await new Promise((resolve) => fixture.listen(0, '127.0.0.1', resolve))
const url = 'http://127.0.0.1:' + fixture.address().port
const browser = await chromium.launch()
const page = await browser.newPage()
const request = page.request
const error = []
page.on('pageerror', (e) => error.push(e.message))
const button = (name) => page.getByRole('button', { name, exact: true })
const posted = async (path, data) => {
  const res = await request.post(host + '/api/' + path, { data })
  if (!res.ok()) throw Error(path + ' ' + res.status() + ' ' + (await res.text()).slice(0, 180))
  return res.json()
}
try {
  const { id } = await posted('projects', {
    repository: 'sample/check-' + Date.now(),
    goal: 'Local synthetic verification'
  })
  await page.goto(host + '/#Settings')
  const chooseProject = async () => {
    await expect(page.locator('.inventory')).toBeVisible({ timeout: 45000 })
    const selector = page.locator('.runtime-tools select')
    if (await selector.count()) await selector.selectOption(id)
  }
  await chooseProject()
  const inventory = page.locator('.inventory')
  const category = (name) => inventory.getByRole('button', { name, exact: true })
  await category('Tools').click({ timeout: 45000 })
  const tool = inventory.getByRole('listitem').filter({ has: page.getByText('grep', { exact: true }) })
  await expect(tool).toBeVisible({ timeout: 45000 })
  await category('Skills').click()
  await inventory
    .getByRole('button', { name: /^View / })
    .first()
    .click()
  await expect(page.getByRole('dialog').locator('.markdown')).toBeVisible()
  await page.keyboard.press('Escape')
  await category('Models').click()
  await expect(inventory.getByText(/claude-haiku-4.5/).first()).toBeVisible()
  await expect(inventory.locator('details,select,input[type=checkbox]')).toHaveCount(0)
  await page.goto(host + '/#' + id)
  await expect(page.getByLabel('Model', { exact: true })).toBeEnabled({ timeout: 35000 })
  await button('Configure tools').click()
  const picker = page.locator('.tool-picker')
  await expect(picker.getByText('Add server', { exact: true })).toBeEnabled({ timeout: 45000 })
  await button('Add server').click()
  const dialog = picker.getByRole('dialog')
  await dialog.getByLabel('Name').fill('temporary-fixture')
  await dialog.getByLabel('Endpoint without credentials').fill('https://example.invalid/mcp')
  await button('Save server').click()
  const server = picker.locator('.tool-picker__item').filter({ hasText: 'temporary-fixture' })
  await expect(server).toBeVisible({ timeout: 30000 })
  await server.getByRole('checkbox').click()
  await expect(dialog).toHaveAccessibleName('Trust temporary-fixture?')
  await button('Trust for this project').click()
  await expect(server.getByRole('checkbox')).toBeChecked()
  await button('Manage server').click()
  await button('Remove server').click()
  await expect(server).toHaveCount(0, { timeout: 30000 })
  const grep = picker.locator('.tool-picker__item').filter({ hasText: 'grep' }).first().getByRole('checkbox')
  const checked = await grep.isChecked()
  await grep.click()
  await expect(grep).toBeEnabled()
  await expect(grep).toBeChecked({ checked: !checked })
  await page.keyboard.press('Escape')
  await expect(picker).toHaveCount(0)
  await page.goto(host + '/#Settings')
  await chooseProject()
  await category('Tools').click({ timeout: 45000 })
  await expect(tool.locator('.inventory-status')).toHaveText(checked ? 'Off in chat' : 'Available in chat', {
    timeout: 45000
  })
  const pref = await (await request.get(host + '/api/delivery/runtime?projectId=' + id)).json()
  const saved = await (
    await request.get(
      host + '/api/delivery/tools/preferences?projectId=' + id + '&account=' + encodeURIComponent(pref.login)
    )
  ).json()
  assert.equal(saved.enabledTools.includes('tool:grep'), !checked)
  assert.equal(saved.servers.length, 0)
  console.log(
    'Read-only inventory, skill preview, model availability, chat MCP management and tool persistence passed.'
  )
  await page.goto(host + '/#' + id)
  await button('Browser').click()
  await page.getByLabel('Local preview address').fill(url)
  await button('Start browser').click()
  const ready = async () => {
    await expect(button('Read page')).toBeEnabled({ timeout: 25000 })
    await expect(page.getByRole('alert')).toHaveCount(0)
  }
  await ready()
  await page.getByText('Manual controls', { exact: true }).click()
  const action = async (name, target, value) => {
    await page.getByLabel('Action', { exact: true }).selectOption(name)
    await page.getByLabel('Target', { exact: true }).fill(target)
    if (value) await page.getByLabel('Value', { exact: true }).fill(value)
    await button('Apply action').click()
    if (target !== '#alert') await ready()
  }
  await action('fill', '#input', 'Ada')
  await action('hover', '#go')
  await action('click', '#go')
  await action('assert', 'Hello Ada')
  await action('click', '#alert')
  await button('Dismiss').click()
  await ready()
  await button('Mobile').click()
  await expect(button('Desktop')).toBeEnabled()
  for (const width of [320, 390, 768, 1280]) {
    await page.setViewportSize({ width, height: 850 })
    assert.ok(
      await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1),
      'page overflow at ' + width
    )
  }
  if (process.env.HARNESS_LIVE === '1') {
    await expect(page.getByText(/Shares visible text and control labels with claude-haiku/)).toBeVisible({
      timeout: 25000
    })
    await page
      .getByLabel('Check with Copilot')
      .fill('Fill #input with Grace, click #go, then assert the literal visible text Hello Grace.')
    await button('Draft check').click()
    await expect(button('Run check')).toBeEnabled({ timeout: 90000 })
    await button('Step').click()
    await expect(button('Resume')).toBeEnabled()
    await button('Resume').click()
    await expect(page.getByText('Visible text check passed')).toBeVisible({ timeout: 20000 })
    await expect(page.locator('.browser-panel pre').first()).toContainText('Hello Grace')
    console.log('Live Copilot scenario, manual step, resume and browser assertion passed.')
  }
  await button('Save screenshot').click()
  await expect(page.getByText(/Screenshot saved in Discussion/)).toBeVisible()
  await button('Stop session').click()
  await expect(button('Start browser')).toBeEnabled()
  const state = await (await request.get(host + '/api/delivery/' + id)).json()
  const screenshot = state.board.history.find((m) => m.screenshot).screenshot
  assert.ok((await request.get(host + '/api/delivery/screenshots/' + id + '/' + screenshot.id)).ok())
  assert.equal(writes, 0)
  assert.equal(escaped, 0)
  assert.deepEqual(error, [])
  console.log('Local browser interactions, dialog, breakpoints, saved image and network restrictions passed.')
} catch (e) {
  console.error(await page.getByRole('alert').allTextContents())
  console.error(
    await page
      .locator('.browser-log')
      .innerText({ timeout: 1000 })
      .catch(() => '')
  )
  throw e
} finally {
  await browser.close()
  fixture.close()
  other.close()
}
