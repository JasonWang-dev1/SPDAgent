const { chromium } = require("playwright-core");
const fs = require("node:fs");
const path = require("node:path");

(async () => {
  const baseUrl = process.env.E2E_BASE_URL || "http://localhost:5048";
  const browserPath = process.env.E2E_BROWSER_PATH || "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";
  const username = process.env.E2E_USERNAME;
  const password = process.env.E2E_PASSWORD;
  const expectOffline = process.env.E2E_EXPECT_OFFLINE === "1";
  const outputDir = process.env.E2E_OUTPUT_DIR || path.join(process.cwd(), ".run", "screenshots");
  fs.mkdirSync(outputDir, { recursive: true });

  if (!username || !password) {
    throw new Error("E2E_USERNAME and E2E_PASSWORD must be set.");
  }

  const browser = await chromium.launch({ headless: true, executablePath: browserPath });
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, locale: "zh-CN" });
  const page = await context.newPage();
  const consoleErrors = [];
  page.on("console", msg => {
    if (msg.type() === "error") consoleErrors.push(msg.text());
  });
  page.on("pageerror", err => consoleErrors.push(`pageerror: ${err.message}`));

  const checks = {};
  await page.goto(baseUrl + "/login", { waitUntil: "domcontentloaded", timeout: 30000 });
  await page.locator(".account-chip").first().click();
  await page.waitForFunction(expected => document.querySelector("#spd-user")?.value === expected, username);
  checks.shortcutFilledUsername = true;
  checks.passwordFieldEmptyAfterShortcut = (await page.locator("#spd-password").inputValue()) === "";

  await page.locator("#spd-password").fill(password);
  await page.locator(".login-submit").click();
  await page.waitForURL(url => url.pathname === "/", { timeout: 30000 });
  await page.waitForTimeout(2500);
  checks.loginRedirectedToDashboard = new URL(page.url()).pathname === "/";
  checks.authCookiePresent = (await context.cookies(baseUrl)).some(c => c.name === "spd.auth");

  const dashboardText = (await page.locator("body").innerText()).replace(/\s+/g, " ");
  checks.dashboardHeading = dashboardText.includes("智能决策概览");

  if (expectOffline) {
    await page.waitForFunction(() => {
      const badge = document.querySelector(".live-badge")?.textContent || "";
      const sync = document.querySelector(".sidebar-status")?.textContent || "";
      return badge.includes("数据源离线") && sync.includes("离线");
    }, { timeout: 30000 });
    checks.offlineBadgeVisible = await page.locator(".live-badge").innerText();
    checks.sidebarStatusText = (await page.locator(".sidebar-status").innerText()).replace(/\s+/g, " ");
    checks.dashboardErrorState = (await page.locator(".data-state--error").allInnerTexts()).map(t => t.replace(/\s+/g, " "));
    await page.screenshot({ path: path.join(outputDir, "dashboard-api-offline.png"), fullPage: true });
  } else {
    const liveBadge = page.locator(".live-badge");
    await liveBadge.waitFor({ state: "visible" });
    checks.liveBadgeText = (await liveBadge.innerText()).replace(/\s+/g, " ");
    checks.sidebarStatusText = (await page.locator(".sidebar-status").innerText()).replace(/\s+/g, " ");
    await page.screenshot({ path: path.join(outputDir, "dashboard-form-login.png"), fullPage: true });

    await page.locator(".sidebar__logout").click();
    await page.waitForURL(url => url.pathname === "/login", { timeout: 30000 });
    checks.logoutRedirectedToLogin = new URL(page.url()).pathname === "/login";
    checks.authCookieRemoved = !(await context.cookies(baseUrl)).some(c => c.name === "spd.auth");

    await page.goto(baseUrl + "/", { waitUntil: "domcontentloaded", timeout: 30000 });
    await page.waitForURL(url => url.pathname === "/login", { timeout: 30000 });
    checks.protectedRouteRedirectsAfterLogout = new URL(page.url()).pathname === "/login";
  }

  checks.consoleErrors = consoleErrors;
  console.log(JSON.stringify(checks, null, 2));
  await browser.close();
})().catch(err => {
  console.error(err);
  process.exit(1);
});
