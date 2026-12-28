// Is there anything to see? Plays the built game (docs/) in a real browser the way a phone does,
// takes screenshots, and fails if the race or the garage comes out black, blank or empty.
//
//   npm run build && npm run test:picture            CHROME=/path/to/chrome if it is not found
//
// It also breaks the browser on purpose, three ways seen on real phones, and checks that the
// game notices and carries on: film buffers that draw nothing, a graphics context taken away in
// mid-race, and no 3D at all.
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { browser, server, shots, url } from './site.mjs';

let failures = 0;
const check = (name, ok, detail = '') => { console.log(`${ok ? '  ok  ' : ' FAIL '} ${name}${detail ? `  (${detail})` : ''}`); if (!ok) failures += 1; };

// What the breakages do to the page before it loads.
const BREAK = {
    // Drawing into any off-screen buffer after the start does nothing, silently.
    film: () => {
        const P = WebGL2RenderingContext.prototype;
        const bound = new WeakMap();
        const bind = P.bindFramebuffer;
        P.bindFramebuffer = function (target, buffer) { if (target !== this.READ_FRAMEBUFFER) bound.set(this, buffer); return bind.call(this, target, buffer); };
        for (const name of ['drawElements', 'drawArrays', 'drawElementsInstanced', 'drawArraysInstanced']) {
            const draw = P[name];
            P[name] = function (...args) { return bound.get(this) ? undefined : draw.apply(this, args); };
        }
    },
    none: () => { const get = HTMLCanvasElement.prototype.getContext; HTMLCanvasElement.prototype.getContext = function (type, ...rest) { return /webgl/.test(type) ? null : get.call(this, type, ...rest); }; }
};

async function phone(breakage = null, view = { width: 360, height: 640 }) {
    const context = await browser.newContext({ viewport: view, deviceScaleFactor: 1, hasTouch: true, isMobile: true });
    if (breakage) await context.addInitScript(BREAK[breakage]);
    const page = await context.newPage();
    page.errors = [];
    page.on('pageerror', (error) => page.errors.push(String(error).slice(0, 200)));
    page.setDefaultTimeout(180000);
    await page.goto(url);
    await page.waitForSelector('.league-card');
    return page;
}

// Takes a screenshot of one element with everything over it hidden, and measures it.
async function look(page, selector, name) {
    const style = await page.addStyleTag({ content: '.race-screen > :not(.race-canvas), .race-screen::after, .garage-preview-panel > :not(.garage-model) { visibility: hidden !important; }' });
    const png = await page.locator(selector).first().screenshot();
    await style.evaluate((node) => node.remove());
    writeFileSync(join(shots, `${name}.png`), png);
    return page.evaluate(async (data) => {
        const image = await createImageBitmap(await (await fetch(`data:image/png;base64,${data}`)).blob());
        const canvas = new OffscreenCanvas(120, 120);
        const pen = canvas.getContext('2d');
        pen.drawImage(image, 0, 0, 120, 120);
        const { data: px } = pen.getImageData(0, 0, 120, 120);
        let black = 0, red = 0, green = 0, blue = 0;
        const colours = new Set();
        for (let i = 0; i < px.length; i += 4) {
            if (Math.max(px[i], px[i + 1], px[i + 2]) < 16) black += 1;
            red += px[i]; green += px[i + 1]; blue += px[i + 2];
            colours.add((px[i] >> 4) << 8 | (px[i + 1] >> 4) << 4 | px[i + 2] >> 4);
        }
        const n = px.length / 4;
        return { black: black / n, colours: colours.size, mean: [red / n, green / n, blue / n] };
    }, png.toString('base64'));
}
const seen = (result) => `${(result.black * 100).toFixed(0)}% black, ${result.colours} colours`;
const visible = (result) => result.black < 0.95 && result.colours > 60;

async function toRace(page, weather) {
    await page.tap('text=QUICK RACE');
    await page.waitForSelector('.garage-preview-panel');
    await page.tap('.garage-continue');
    if (weather) await page.tap(`.race-options >> text="${weather}"`);
    await page.tap('text=ENTER THE RACE');
}
const speed = (page) => page.evaluate(() => Number(document.querySelector('.hud-speed strong')?.textContent || 0));

try {
    // QUICK=1 leaves out the three weathers, the garage and the broken film.
    if (!process.env.QUICK) for (const weather of ['CLEAR DAY', 'STORM', 'NIGHT RAIN']) {
        const page = await phone();
        await toRace(page, weather);
        await page.waitForSelector('.turn-phone');
        if (weather === 'CLEAR DAY') {
            await page.waitForTimeout(5000);
            check('the race waits while the phone question is open', !(await page.$('.hud-dash')) && !(await page.$('.race-countdown')));
        }
        await page.tap('.turn-phone button');
        await page.waitForSelector('.hud-dash');
        await page.waitForTimeout(4000);
        const result = await look(page, '.race-canvas', `race-${weather.toLowerCase().replace(' ', '-')}`);
        check(`upright race, ${weather.toLowerCase()}: the track can be seen`, visible(result), `${seen(result)}, ${await speed(page)} km/h`);
        check('  no page errors', !page.errors.length, page.errors.join('; '));
        await page.context().close();
    }

    if (!process.env.QUICK) {
        const page = await phone();
        await page.tap('text=QUICK RACE');
        await page.waitForSelector('.garage-model[data-preview="live"]');
        const box = await page.locator('.garage-model canvas').boundingBox();
        check('garage: the preview fills its panel', box.width > 300 && box.height > 150, `${Math.round(box.width)}x${Math.round(box.height)}`);
        await page.tap('[aria-label="Cobalt"], .paint-swatches button:nth-child(2)');
        await page.waitForTimeout(1500);
        const blue = await look(page, '.garage-model', 'garage-blue');
        await page.tap('.paint-swatches button:nth-child(1)');
        await page.waitForTimeout(1500);
        const red = await look(page, '.garage-model', 'garage-red');
        check('garage: a car can be seen', red.colours > 40, seen(red));
        check('garage: new paint shows', red.mean[0] - blue.mean[0] > 2 && blue.mean[2] - red.mean[2] > 2, `red ${red.mean.map(Math.round)} blue ${blue.mean.map(Math.round)}`);
        await page.context().close();
    }

    if (!process.env.QUICK) {
        const page = await phone('film');
        await toRace(page, 'CLEAR DAY');
        await page.tap('.turn-phone button');
        await page.waitForSelector('.hud-dash');
        await page.waitForTimeout(6000);
        const result = await look(page, '.race-canvas', 'broken-film');
        check('film effects draw nothing: the race drops them and can be seen', visible(result), seen(result));
        await page.context().close();
    }

    {
        const page = await phone();
        await toRace(page, 'CLEAR DAY');
        await page.tap('.turn-phone button');
        await page.waitForSelector('.hud-dash');
        const progress = () => page.evaluate(() => parseFloat(document.querySelector('.race-progress-track i')?.style.width || 0));
        for (let i = 0; i < 120 && await progress() < 4; i += 1) await page.waitForTimeout(1000);
        const before = await progress();
        // Taken away and handed back a moment later, as a phone does.
        await page.evaluate(() => {
            const lose = document.querySelector('.race-canvas canvas').getContext('webgl2').getExtension('WEBGL_lose_context');
            lose.loseContext();
            setTimeout(() => lose.restoreContext(), 700);
        });
        await page.waitForSelector('.race-notice');
        await page.waitForSelector('.hud-dash', { state: 'detached' });
        await page.waitForSelector('.hud-dash');
        const after = await progress();
        const said = await page.evaluate(() => document.querySelector('.race-notice')?.textContent || '');
        check('graphics taken away in mid-race: the same race carries on', after >= before - 0.6 && after > 3, `${before.toFixed(1)}% of the race before, ${after.toFixed(1)}% after`);
        check('  and it says so, with the graphics as they were', /Carrying on/.test(said) && !/lighter/.test(said), said);
        await page.waitForTimeout(4000);
        const result = await look(page, '.race-canvas', 'context-lost');
        check('  and it can be seen', visible(result), seen(result));
        await page.context().close();
    }

    {
        // Turned to landscape while the race loads, then looked at on every count.
        const page = await phone();
        await toRace(page, 'NIGHT RAIN');
        await page.waitForSelector('.race-message');
        await page.setViewportSize({ width: 740, height: 340 });
        // A slow machine cannot photograph every count, so whichever ones it catches are judged.
        await page.waitForSelector('.race-countdown');
        let caught = 0;
        for (let turn = 0; turn < 6 && await page.$('.race-countdown'); turn += 1) {
            const wide = turn % 2 === 0;
            const count = await page.evaluate(() => document.querySelector('.race-countdown span')?.textContent);
            const size = await page.evaluate(() => { const c = document.querySelector('.race-canvas canvas'); const box = c.getBoundingClientRect(); return [Math.round(box.width), Math.round(box.height), c.width, c.height, innerWidth, innerHeight]; });
            const png = await page.screenshot();
            if (!(await page.$('.race-countdown')) && caught) break;
            caught += 1;
            writeFileSync(join(shots, `countdown-${turn}.png`), png);
            const fills = size[0] === size[4] && size[1] === size[5] && Math.abs(size[2] / size[3] - size[4] / size[5]) < 0.03;
            check(`countdown ${count}: the picture fills the ${wide ? 'turned' : 'resized'} screen`, fills, `canvas ${size[2]}x${size[3]} shown at ${size[0]}x${size[1]} on ${size[4]}x${size[5]}`);
            const result = await page.evaluate(async (data) => {
                const image = await createImageBitmap(await (await fetch(`data:image/png;base64,${data}`)).blob());
                const canvas = new OffscreenCanvas(120, 60), pen = canvas.getContext('2d');
                pen.drawImage(image, 0, 0, 120, 60);
                const { data: px } = pen.getImageData(0, 0, 120, 60);
                const colours = new Set(); let black = 0;
                for (let i = 0; i < px.length; i += 4) { if (Math.max(px[i], px[i + 1], px[i + 2]) < 16) black += 1; colours.add((px[i] >> 4) << 8 | (px[i + 1] >> 4) << 4 | px[i + 2] >> 4); }
                return { black: black / 7200, colours: colours.size };
            }, png.toString('base64'));
            check(`countdown ${count}: the whole scene is there`, visible(result), seen(result));
            await page.setViewportSize(wide ? { width: 740, height: 390 } : { width: 740, height: 340 });
            await page.waitForTimeout(120);
        }
        await page.context().close();
    }

    {
        const page = await phone('none');
        check('no 3D at all: the menus still work', Boolean(await page.$('.league-card')));
        await page.tap('text=QUICK RACE');
        await page.waitForTimeout(1500);
        const picture = await look(page, '.garage-model', 'no-3d-garage');
        check('no 3D at all: the garage shows a picture', picture.colours > 40, seen(picture));
        await page.tap('.garage-continue');
        await page.tap('text=ENTER THE RACE');
        await page.waitForSelector('.overlay-card');
        check('no 3D at all: the race says why it cannot start', /3D graphics/.test(await page.innerText('.overlay-card')));
        await page.context().close();
    }
} catch (error) {
    check('the test ran to the end', false, String(error).slice(0, 400));
}
await browser.close();
server.close();
console.log(failures ? `\n${failures} picture check(s) failed. Screenshots are in .picture-test/` : '\nEverything that should be seen can be seen.');
process.exit(failures ? 1 : 0);
