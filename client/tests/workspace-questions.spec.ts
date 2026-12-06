import { expect, test } from '@playwright/test'
import type { BoardData } from '../src/delivery/api'

test('answer a form from discussion and inbox, then continue without typing a message', async ({
  page,
  request
}, testInfo) => {
  const project = await (
    await request.post('/api/projects', { data: { repository: 'demo/forms', goal: 'Synthetic decisions' } })
  ).json()
  const state: BoardData = await (await request.get('/api/delivery/' + project.id)).json()
  const questions = (state.board.questions = [
    {
      id: 'layout',
      text: 'Choose a layout',
      kind: 'single',
      options: ['Compact', 'Spacious'],
      allowOther: true
    },
    { id: 'scope', text: 'Which clients?', kind: 'multiple', options: ['Web', 'Mobile'], allowOther: true }
  ])
  const at = new Date().toISOString()
  state.board.history.push({
    role: 'Copilot',
    text: '2 decisions needed',
    questionIds: ['layout', 'scope'],
    at
  })
  await page.route('**/api/delivery/runtime?*', (r) =>
    r.fulfill({
      json: { login: 'fixture', models: [{ id: 'claude-haiku-4.5', name: 'Haiku', efforts: [] }] }
    })
  )
  await page.route('**/api/delivery/' + project.id, (r) => r.fulfill({ json: state }))
  await page.route('**/api/delivery/decisions', (r) => {
    const data = r.request().postDataJSON()
    const q = state.board.questions.find((q) => q.id === data.questionId)!
    q.answer = [...data.selections, data.other].filter(Boolean).join('; ')
    state.board.decisions.push(q.text + ' ' + q.answer)
    state.version++
    return r.fulfill({ json: state })
  })
  await page.route('**/api/delivery/chat', (r) => {
    const data = r.request().postDataJSON()
    state.board.history.push({ role: 'You', text: data.text, at })
    return r.fulfill({
      body: JSON.stringify({ kind: 'done', state }) + '\n',
      contentType: 'application/x-ndjson'
    })
  })
  await page.goto('/#' + project.id)
  const group = page.getByRole('group', { name: questions[0].text })
  await expect(group.locator('legend')).toBeInViewport()
  await expect(group.getByRole('button')).toBeDisabled()
  await group.getByLabel('Compact').check()
  await group.getByLabel('Spacious').check()
  await expect(group.getByLabel('Compact')).not.toBeChecked()
  await page.screenshot({ path: testInfo.outputPath('decisions-desktop.png'), fullPage: true })
  await group.getByRole('button').click()
  await expect(page.getByRole('log').getByText('Spacious', { exact: true })).toBeVisible()
  await page.getByRole('navigation', { name: 'Project views' }).getByRole('button', { name: /Inbox/ }).click()
  await page.setViewportSize({ width: 390, height: 844 })
  const multi = page.getByRole('group', { name: 'Which clients?' })
  await multi.getByLabel('Web').check()
  await multi.getByLabel('Mobile').check()
  await multi.getByLabel('Other', { exact: true }).check()
  await expect(multi.getByRole('button')).toBeDisabled()
  await multi.getByLabel('Other answer').fill('Desktop')
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy()
  await page.screenshot({ path: testInfo.outputPath('decisions-mobile.png'), fullPage: true })
  await multi.getByRole('button').click()
  await page.getByRole('button', { name: 'Continue with answers' }).click()
  const log = page.getByRole('log')
  await expect(log.getByText('Web; Mobile; Desktop', { exact: true })).toBeVisible()
  await expect(log.getByText('Continue using my saved answers.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Continue with answers' })).toHaveCount(0)
  await page.getByRole('button', { name: 'Capture local screenshot' }).click()
  const dialog = page.getByRole('dialog')
  await expect(dialog.getByRole('button', { name: 'Capture desktop' })).toBeDisabled()
  await dialog.getByLabel('Local preview URL').fill('http://localhost:3000/')
  await expect(dialog.getByRole('button', { name: 'Capture mobile' })).toBeEnabled()
})
