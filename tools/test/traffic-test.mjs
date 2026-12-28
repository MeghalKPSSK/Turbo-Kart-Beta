// Who is on the road, in the built game (docs/) running in a real browser. Starts races through
// the menus, as a player does, and counts what is solid on the road besides the racers.
//
//   npm run build && npm run test:traffic          ALL=1 also starts every other tournament round
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { CUPS } from '../../src/game/data/career.js';
import { browser, server, shots, url } from './site.mjs';

let failures = 0;
const check = (name, ok, detail = '') => { console.log(`${ok ? '  ok  ' : ' FAIL '} ${name}${detail ? `  (${detail})` : ''}`); if (!ok) failures += 1; };
const SETTINGS = 'turbo-road-league-settings-v1', PROFILE = 'turbo-road-league-profile-v4';

async function open(save = null) {
    const context = await browser.newContext({ viewport: { width: 960, height: 540 } });
    await context.addInitScript(([key, profile, value]) => {
        localStorage.setItem(key, JSON.stringify({ quality: 'low', keysVersion: 2 }));
        if (value && !sessionStorage.getItem('seeded')) { sessionStorage.setItem('seeded', '1'); localStorage.setItem(profile, JSON.stringify(value)); }
    }, [SETTINGS, PROFILE, save]);
    const page = await context.newPage();
    page.setDefaultTimeout(180000);
    page.toasts = [];
    await page.goto(url);
    await page.waitForSelector('.league-card');
    return page;
}

async function road(page, name) {
    for (;;) {
        await page.waitForSelector('.hud-dash, .scene-overlay button, .race-countdown');
        if (await page.$('.hud-dash')) break;
        const skip = await page.$('.scene-overlay button:has-text("SKIP")');
        if (skip) await skip.click().catch(() => {});
        await page.waitForTimeout(300);
    }
    writeFileSync(join(shots, `${name}.png`), await page.screenshot());
    const found = await page.evaluate(() => {
        const { eventKind, racers, civilians } = document.querySelector('.race-canvas').dataset;
        return { eventKind, racers: Number(racers), civilians: Number(civilians), pill: document.querySelector('.race-lap-pill').innerText.replace(/\s+/g, ' '), label: document.querySelector('.race-event-label').innerText.replace(/\s+/g, ' ') };
    });
    await page.context().close();
    return found;
}
const say = (r) => `${r.label}: ${r.eventKind}, ${r.racers} racers, ${r.civilians} others on the road, "${r.pill}"`;

const cup = async (item, round) => {
    const page = await open(round ? { version: 4, activeCup: { id: item.id, round, points: {} }, stars: Object.fromEntries(Array.from({ length: 48 }, (_, i) => [`${i < 24 ? 'car' : 'bike'}${Math.floor((i % 24) / 6) + 1}-${i % 6 + 1}`, 3])) } : null);
    await page.click('text=TOURNAMENTS');
    if (round) await page.click(`text=RACE ROUND ${round + 1}`);
    else await page.click(`.cup-card:has-text("${item.name}") button`);
    await page.click('.garage-continue');
    return road(page, `traffic-${item.id}-${round + 1}`);
};
const quick = async (route, street) => {
    const page = await open();
    await page.click('text=QUICK RACE');
    await page.click('.garage-continue');
    if (street) await page.click('text="STREET RACE"');
    await page.click(`.course-card:has-text("${route}")`);
    await page.click('text=ENTER THE RACE');
    return road(page, `traffic-quick-${street ? 'street' : 'closed'}`);
};
const closed = (r, racers) => r.eventKind === 'closed-circuit' && r.civilians === 0 && r.racers === racers && /LAP/.test(r.pill);

try {
    let r = await cup(CUPS.find((item) => item.id === 'city-lights'), 0);
    check('City Lights Cup, round 1, Meridian Downtown: player and 8 rivals, no traffic', closed(r, 9) && /ROUND 1/.test(r.label) && /Meridian Downtown/i.test(r.label), say(r));
    r = await quick('Saltgate Night GP', false);
    check('quick race on a street circuit: no traffic', closed(r, 9), say(r));
    let page = await open();
    await page.click('.league-card');
    await page.click('.story-card:has-text("Cold Start")');
    await page.click('text=BUILD YOUR RIDE');
    await page.click('.garage-continue');
    r = await road(page, 'traffic-campaign');
    check('campaign circuit race: player and 5 rivals, no traffic', closed(r, 6), say(r));
    r = await quick('Crosstown', true);
    check('street race: traffic on the road', r.eventKind === 'street' && r.civilians > 0 && r.racers === 9 && /TO GO/.test(r.pill), say(r));
    page = await open();
    await page.click('text=QUICK RACE');
    await page.click('.garage-continue');
    await page.click('text="STREET RACE"');
    const offered = await page.locator('.course-card b').allInnerTexts();
    check('street races are only offered on the open roads', offered.length === 4, offered.join(', '));
    await page.context().close();
    if (process.env.ALL) for (const item of CUPS) for (let round = item.id === 'city-lights' ? 1 : 0; round < item.tracks.length; round += 1) {
        r = await cup(item, round);
        check(`${item.name}, round ${round + 1}: no traffic`, closed(r, 9), say(r));
    }
} catch (error) {
    check('the test ran to the end', false, String(error).slice(0, 500));
}
await browser.close();
server.close();
console.log(failures ? `\n${failures} traffic check(s) failed. Screenshots are in .picture-test/` : '\nOnly racers on closed circuits, traffic on open roads.');
process.exit(failures ? 1 : 0);
