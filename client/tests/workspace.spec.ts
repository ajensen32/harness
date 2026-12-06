import { expect, test } from '@playwright/test'

test('plan an idea without a repository and link a shared service', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Add project' }).click()
  await page.getByRole('button', { name: 'Idea' }).click()
  await page.getByLabel('Application name').fill('Quarterly reports')
  await page.getByLabel('Project goal').fill('Create a preview')
  await page.getByRole('button', { name: 'Save project' }).click()
  await page.getByRole('button', { name: /Quarterly reports/ }).click()
  await page.getByRole('button', { name: 'Open workspace' }).click()
  await page.getByRole('button', { name: 'Project settings' }).click()
  await page.getByRole('button', { name: 'Link repository' }).click()
  await page.getByLabel('Owner/repository').fill('sample/shared')
  await page.getByLabel('Allowed folder').fill('apps/reports')
  await page.getByLabel('Application knowledge').fill('Run on Fridays.')
  await page.getByRole('button', { name: 'Save settings' }).click()
  await expect(page.getByText(/Service · sample\/shared/)).toBeVisible()
  await expect(page.getByLabel('Chat mode')).toHaveCount(0)
  await page.getByRole('button', { name: 'Project settings' }).click()
  await page.getByLabel('Compare recommendations without acting').check()
  await page.getByRole('button', { name: 'Save settings' }).click()
  await expect(page.getByText(/Compare an AI recommendation/)).toBeVisible()
  await page.reload()
  await expect(page.getByText(/Compare an AI recommendation/)).toBeVisible()
  await expect(page.getByRole('switch', { name: 'Workflow autonomy' })).not.toBeChecked()
  await page.screenshot({ path: 'test-results/project-desktop.png' })
  await page.setViewportSize({ width: 390, height: 844 })
  await page.getByRole('button', { name: 'Use dark theme' }).click()
  await page.screenshot({ path: 'test-results/project-mobile-dark.png', fullPage: true })
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
})

test('composer uses selected model, checked attachments and the browser speech adapter', async ({
  page,
  request
}) => {
  const project = await (
    await request.post('/api/projects', { data: { repository: 'demo/composer', goal: 'Verify composer' } })
  ).json()
  await page.addInitScript(() => {
    Object.assign(window, {
      SpeechRecognition: class {
        onresult?: (event: unknown) => void
        onend?: () => void
        start() {
          this.onresult?.({ results: [[{ transcript: 'Describe this image' }]] })
          this.onend?.()
        }
        abort() {}
      }
    })
  })
  await page.route('**/api/delivery/runtime?*', (r) =>
    r.fulfill({
      json: {
        copilot: true,
        login: 'fixture',
        skills: [],
        models: [
          { id: 'claude-haiku-4.5', name: 'Small', vision: false, efforts: [] },
          { id: 'gemini-flash', name: 'Vision', vision: true, efforts: ['low', 'high'] }
        ]
      }
    })
  )
  let sent: Record<string, unknown> = {}
  await page.route('**/api/delivery/chat', async (r) => {
    sent = r.request().postDataJSON()
    await r.fulfill({ status: 409, json: { title: 'Synthetic rejection' } })
  })
  await page.goto('/#' + project.id)
  await page.getByRole('button', { name: 'Dictate' }).click()
  await expect(page.getByLabel('Project message')).toHaveValue('Describe this image')
  await page.getByLabel('Choose files').setInputFiles([
    { name: 'sample.png', mimeType: 'image/png', buffer: Buffer.from('89504e470d0a1a0a', 'hex') },
    { name: 'example.md', mimeType: 'text/markdown', buffer: Buffer.from('sample') }
  ])
  await expect(page.getByRole('button', { name: 'Ask agent' })).toBeDisabled()
  await page.getByLabel('Model', { exact: true }).selectOption('gemini-flash')
  await page.getByLabel('Reasoning effort').selectOption('low')
  await page.getByRole('button', { name: 'Ask agent' }).click()
  await expect(page.getByText('Synthetic rejection')).toBeVisible()
  expect(sent).toMatchObject({
    model: 'gemini-flash',
    effort: 'low',
    account: 'fixture',
    files: [{ name: 'sample.png' }, { name: 'example.md' }]
  })
  await expect(page.getByLabel('Project message')).toHaveValue('Describe this image')
  await page.getByRole('button', { name: 'Remove sample.png' }).click()
  await expect(page.getByRole('button', { name: 'Remove sample.png' })).toHaveCount(0)
})
