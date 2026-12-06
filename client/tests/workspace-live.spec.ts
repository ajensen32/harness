import { expect, test } from '@playwright/test'

test('select multiple GitHub repositories and persist them as one project', async ({ page }) => {
  await page.route('**/api/repositories?*', (r) =>
    r.fulfill({
      json: { account: 'fixture', repositories: ['demo/web', 'demo/service', 'demo/ops'], checkouts: [] }
    })
  )
  await page.goto('/')
  await page.getByRole('button', { name: 'Add project' }).click()
  const dialog = page.getByRole('dialog')
  await dialog.getByRole('button', { name: 'demo/web', exact: true }).click()
  const search = dialog.getByLabel('GitHub repository')
  await search.fill('ops')
  await expect(dialog.getByText('demo/service')).toHaveCount(0)
  await dialog.getByRole('button', { name: 'demo/ops', exact: true }).click()
  await search.fill('other/manual')
  await dialog.getByRole('button', { name: 'Add repository' }).click()
  await dialog.getByLabel('Application name').fill('Connected apps')
  await dialog.getByLabel('Project goal').fill('Verify registration')
  await dialog.getByRole('button', { name: 'Save project' }).click()
  await page.getByRole('button', { name: /Connected apps/ }).click()
  await page.getByRole('button', { name: 'Open workspace' }).click()
  await page.reload()
  await expect(page.getByText('GitHub · demo/web')).toBeVisible()
  await expect(page.getByText(/Service · demo\/ops/)).toBeVisible()
  await expect(page.getByText(/Service · other\/manual/)).toBeVisible()
})

test('live transcript, safe output, workflow steps and an additional instruction', async ({
  page,
  request
}) => {
  const p = await (
    await request.post('/api/projects', { data: { repository: 'demo/live', goal: 'Synthetic trace' } })
  ).json()
  const at = new Date().toISOString()
  const steps = [
    { kind: 'tool', text: 'read_project', at, callId: 'call-1' },
    { kind: 'success', text: 'Completed', at, callId: 'call-1' }
  ]
  const markdown =
    '## Implementation notes\n\n**Ready** for review.\n\n|File|Action|\n|---|---|\n|main.cs|Edit|\n\n```cs\nvar answer = 42;\n```\n\n[Unsafe](javascript:alert(1)) ![external](https://invalid.test/x.png) <script>alert(2)</script>'
  const history = [
    { role: 'You', text: 'Check the project', at },
    { role: 'You', text: 'Include tests', at },
    { role: 'Copilot', text: markdown, steps, model: 'fixture', at }
  ]
  await page.route('**/api/delivery/runtime?*', (r) =>
    r.fulfill({
      json: {
        copilot: true,
        login: 'fixture',
        skills: [],
        models: [{ id: 'claude-haiku-4.5', name: 'Haiku', efforts: [] }]
      }
    })
  )
  await page.addInitScript(
    ({ history, steps, p }) => {
      const original = window.fetch.bind(window)
      let stream: ReadableStreamDefaultController<Uint8Array>
      const send = (value: unknown) => stream.enqueue(new TextEncoder().encode(JSON.stringify(value) + '\n'))
      window.fetch = async (input, options) => {
        if (String(input).endsWith('/delivery/chat')) {
          return new Response(
            new ReadableStream({
              start(c) {
                stream = c
                send({ kind: 'start', turnId: 'synthetic' })
                send(steps[0])
                send({ kind: 'delta', text: '**Working** on your request' })
              }
            })
          )
        }
        if (String(input).endsWith('/delivery/steer')) {
          const body = JSON.parse(String(options?.body))
          if (body.turnId !== 'synthetic' || body.text !== 'Include tests')
            return new Response('{}', { status: 409 })
          send(steps[1])
          send({
            kind: 'done',
            state: {
              project: p,
              version: 1,
              board: { history, decisions: [], questions: [], items: [], inbox: [], revision: 0 }
            }
          })
          stream.close()
          return Response.json(true)
        }
        return original(input, options)
      }
    },
    { history, steps, p }
  )
  await page.goto('/#' + p.id)
  const composer = page.getByLabel('Project message')
  await composer.fill('Check the project')
  await page.getByRole('button', { name: 'Ask agent' }).click()
  await expect(composer).toHaveValue('')
  await expect(page.getByRole('log').getByText('Check the project')).toBeVisible()
  await expect(page.getByRole('log').getByText('Working', { exact: true })).toBeVisible()
  await expect(
    page.getByLabel('Workflow', { exact: true }).getByText('read_project', { exact: false })
  ).toBeVisible()
  await page.getByRole('link', { name: 'Activity', exact: true }).click()
  await page
    .getByRole('navigation', { name: 'Projects' })
    .getByRole('link', { name: /demo\/live/ })
    .click()
  await expect(page.getByRole('log').getByText('Working', { exact: true })).toBeVisible()
  await composer.fill('Include tests')
  await page.getByRole('button', { name: 'Add context' }).click()
  await expect(page.getByRole('heading', { name: 'Implementation notes' })).toBeVisible()
  await expect(page.getByRole('cell', { name: 'main.cs' })).toBeVisible()
  await expect(page.getByRole('log').locator('pre code')).toContainText('42')
  await expect(page.getByRole('log').locator('img,script,a[href^="javascript"]')).toHaveCount(0)
  await expect(page.getByRole('log').getByText('Include tests')).toHaveCount(1)
  await page.screenshot({ path: 'test-results/turn.png' })
  await page.setViewportSize({ width: 390, height: 844 })
  await page.getByRole('button', { name: 'Workflow' }).click()
  await expect(page.getByRole('region', { name: 'Workflow' })).toBeVisible()
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
})

test('choose a folder, scan its checkouts and keep the selected path', async ({ page }) => {
  const path = 'C:\\Projects\\Portal'
  await page.route('**/api/folder', (r) => r.fulfill({ json: { path } }))
  await page.route('**/api/repositories?*', (r) =>
    r.fulfill({
      json: { repositories: [], checkouts: [{ name: 'Portal', path, repository: 'demo/portal' }] }
    })
  )
  await page.goto('/')
  await page.getByRole('button', { name: 'Add project' }).click()
  const dialog = page.getByRole('dialog')
  await dialog.getByRole('button', { name: 'Local folder' }).click()
  await dialog.getByRole('button', { name: 'Choose folder' }).click()
  await expect(dialog.getByLabel('Local folder')).toHaveValue(path)
  await expect(dialog.getByRole('button', { name: /demo\/portal/ })).toHaveAttribute('aria-pressed', 'true')
  await page.keyboard.press('Escape')
})
