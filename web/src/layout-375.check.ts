import { chromium } from 'playwright'
import playwrightConfig from '../playwright.config.ts'

const baseUrl = process.env.LAYOUT_375_URL ?? 'http://127.0.0.1:4173'

const browser = await chromium.launch({ headless: true })
try {
  const context = await browser.newContext({
    viewport: playwrightConfig.viewport,
  })
  const page = await context.newPage()
  await page.goto(baseUrl, { waitUntil: 'networkidle' })

  const overflow = await page.evaluate(() => {
    const root = document.documentElement
    const body = document.body
    return {
      documentScrollWidth: root.scrollWidth,
      documentClientWidth: root.clientWidth,
      bodyScrollWidth: body.scrollWidth,
      bodyClientWidth: body.clientWidth,
    }
  })

  const hasOverflow =
    overflow.documentScrollWidth > overflow.documentClientWidth ||
    overflow.bodyScrollWidth > overflow.bodyClientWidth

  if (hasOverflow) {
    console.error(
      `Horizontal overflow at 375 CSS pixels: document ${overflow.documentScrollWidth}>${overflow.documentClientWidth}, body ${overflow.bodyScrollWidth}>${overflow.bodyClientWidth}`,
    )
    process.exitCode = 1
  }

  await context.close()
} finally {
  await browser.close()
}
