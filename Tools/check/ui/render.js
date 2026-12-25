// Ui.dll이 적은 자리(JSON)를 게임의 글꼴과 그림으로 그려 봄: node Tools/check/ui/render.js <폴더> ko|en
// 폭을 넘는 글은 빨간 테두리로 보이고, 글로도 적음 (하나라도 있으면 1로 끝남)
const fs = require('fs'), path = require('path');
let chromium; try { ({ chromium } = require('playwright')); } catch { console.log('playwright가 없어 그림은 건너뜀'); process.exit(0); }
const [dir, lang] = process.argv.slice(2), res = path.join(__dirname, '../../../Assets/Resources');
const b64 = f => fs.readFileSync(f).toString('base64');
const sprite = keys => { for (const k of (keys || '').split('|')) { const f = path.join(res, 'PixelArt', k + '.png'); if (fs.existsSync(f)) return 'data:image/png;base64,' + b64(f); } return null; };
const rich = t => t.replace(/<color=(#\w+)>/g, '<span style="color:$1">').replace(/<size=(\d+)>/g, '<span style="font-size:$1px">').replace(/<\/(color|size)>/g, '</span>').replace(/\n/g, '<br>');
(async () => {
  const browser = await chromium.launch(), page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
  let bad = 0;
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.json')).sort()) {
    let html = '';
    for (const i of JSON.parse(fs.readFileSync(path.join(dir, f), 'utf8'))) {
      const at = `position:absolute;left:${i.x}px;top:${i.y}px;width:${i.w}px;height:${i.h}px;`;
      if (i.kind === 'box' && !i.sprite) html += `<div style="${at}background:${i.color}"></div>`;
      else if (i.kind === 'box') { const s = sprite(i.sprite), a = i.color.match(/([\d.]+)\)$/)[1]; html += s ? `<img src="${s}" style="${at}object-fit:contain;image-rendering:pixelated;opacity:${a}">` : `<div class="lost" data-k="${i.sprite}" style="${at}background:#f0f"></div>`; }
      else {
        const v = i.align & 256 ? 'flex-start' : i.align & 512 ? 'center' : 'flex-end', h = i.align & 1 ? 'left' : i.align & 2 ? 'center' : 'right';
        html += `<div style="${at}display:flex;align-items:${v}"><div class="t" data-w="${i.w}" data-h="${i.h}" style="width:100%;text-align:${h};color:${i.color};font-size:${i.size}px;white-space:${i.wrap ? 'pre-wrap' : 'pre'}"><span>${rich(i.text)}</span></div></div>`;
      }
    }
    await page.setContent(`<style>@font-face{font-family:L;src:url(data:font/ttf;base64,${b64(path.join(res, 'Fonts/PixelifySans-Regular.ttf'))})}@font-face{font-family:K;src:url(data:font/ttf;base64,${b64(path.join(res, 'Fonts/Galmuri11.ttf'))})}body{margin:0;background:#8d9a78;font-family:${lang === 'ko' ? 'K,L' : 'L,K'};line-height:1.2}</style>${html}`);
    await page.evaluate(() => document.fonts.ready);
    const over = await page.evaluate(() => [...document.querySelectorAll('.t')].filter(e => { const r = e.firstChild.getBoundingClientRect(); const o = r.width > +e.dataset.w + 1 || r.height > +e.dataset.h + 6; if (o) e.style.outline = '3px solid red'; return o; }).map(e => '넘침: ' + e.innerText).concat([...document.querySelectorAll('.lost')].map(e => '그림 없음: ' + e.dataset.k)));
    for (const o of new Set(over)) { console.log(`  ${lang} ${f}: ${o}`); bad++; }
    await page.screenshot({ path: path.join(dir, f.replace('.json', '.png')) });
  }
  await browser.close();
  console.log(`그림 (${lang}) 문제 ${bad}`);
  process.exit(bad ? 1 : 0);
})();
