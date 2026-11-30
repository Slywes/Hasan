// Önizleme ekran görüntüleri: node cek.cjs <sunucu-url> <çıktı-klasörü> gorunum:saat ...
const { chromium } = require('playwright');
(async () => {
  const [, , base, out, ...shots] = process.argv;
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1600, height: 900 } });
  page.on('console', m => { if (m.type() === 'error') console.log('konsol:', m.text()); });
  for (const s of shots) {
    const [g, t, yw, extra] = s.split(":");          // örn. oyun:gunduz:20:fx=-30,fz=5,fy=3
    const ex = extra ? "&" + extra.split(",").join("&") : "";
    await page.goto(`${base}/index.html?gorunum=${g}&saat=${t}${yw ? "&yaw=" + yw : ""}${ex}`);
    await page.waitForFunction('window.READY === true', null, { timeout: 300000 });
    await page.screenshot({ path: `${out}/${g}_${t}${yw ? "_" + yw : ""}${extra ? "_" + extra.replace(/[=,]/g, "") : ""}.png` });
    console.log('çekildi', g, t);
  }
  await browser.close();
})();
