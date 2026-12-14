const { chromium } = require("playwright");
const fs = require("node:fs");
const path = require("node:path");

(async () => {
  const baseUrl = process.env.E2E_BASE_URL || "http://localhost:5048";
  const storageState = process.env.E2E_STORAGE_STATE;
  const outputDir = process.env.E2E_OUTPUT_DIR || path.join(process.cwd(), ".run", "screenshots");
  fs.mkdirSync(outputDir, { recursive: true });

  const browser = await chromium.launch({ headless: true, executablePath: process.env.E2E_BROWSER_PATH || undefined });
  const errors = [];
  const results = [];

  async function inspect(context, route, viewportName, screenshotName) {
    const page = await context.newPage();
    page.on("console", msg => {
      if (msg.type() === "error") errors.push(`${viewportName} ${route} console: ${msg.text()}`);
    });
    page.on("pageerror", err => errors.push(`${viewportName} ${route} pageerror: ${err.message}`));
    page.on("requestfailed", req => {
      if (!req.url().includes("_blazor")) errors.push(`${viewportName} ${route} requestfailed: ${req.url()} ${req.failure()?.errorText}`);
    });

    const response = await page.goto(baseUrl + route, { waitUntil: "domcontentloaded", timeout: 30000 });
    await page.waitForTimeout(2500);
    const summary = await page.evaluate(() => {
      const text = (selector) => document.querySelector(selector)?.textContent?.trim().replace(/\s+/g, " ");
      return {
        url: location.pathname + location.search,
        title: document.title,
        heading: text("h2.page-head__title, h1"),
        loginHeading: text(".login-aside__headline"),
        loading: document.querySelectorAll(".data-state--loading").length,
        errors: [...document.querySelectorAll(".data-state--error")].map(el => el.textContent.trim().replace(/\s+/g, " ")),
        emptyHints: [...document.querySelectorAll(".empty-hint, .data-state:not(.data-state--error):not(.data-state--loading)")]
          .map(el => el.textContent.trim().replace(/\s+/g, " ")).filter(Boolean).slice(0, 8),
        kpis: document.querySelectorAll(".kpi-card").length,
        tableRows: document.querySelectorAll(".data-table tbody tr").length,
        supplierRows: document.querySelectorAll(".supplier-row, .data-table tbody tr").length,
        liveText: text(".live-badge"),
        syncText: text(".sidebar-status")
      };
    });
    await page.screenshot({ path: path.join(outputDir, screenshotName), fullPage: true });
    results.push({ route, viewport: viewportName, status: response?.status(), ...summary });
    await page.close();
  }

  if (storageState && fs.existsSync(storageState)) {
    const authContext = await browser.newContext({
      storageState,
      viewport: { width: 1440, height: 1000 },
      locale: "zh-CN"
    });
    for (const [route, name] of [
      ["/", "dashboard-desktop.png"],
      ["/consumables", "consumables-desktop.png"],
      ["/alerts", "alerts-desktop.png"],
      ["/suppliers", "suppliers-desktop.png"]
    ]) {
      await inspect(authContext, route, "desktop", name);
    }
    await authContext.close();

    const mobileContext = await browser.newContext({
      storageState,
      viewport: { width: 390, height: 844 },
      locale: "zh-CN",
      isMobile: true
    });
    await inspect(mobileContext, "/", "mobile", "dashboard-mobile.png");
    await mobileContext.close();
  }

  const publicContext = await browser.newContext({ viewport: { width: 1440, height: 1000 }, locale: "zh-CN" });
  await inspect(publicContext, "/login", "desktop", "login-desktop.png");
  await publicContext.close();

  await browser.close();
  console.log(JSON.stringify({ results, errors }, null, 2));
})().catch(err => {
  console.error(err);
  process.exit(1);
});

