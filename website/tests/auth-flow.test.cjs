// Offline flow regression: actual handlers/client scripts, mocked Linkvertise/Redis/files.
// Run with Node: node website/tests/auth-flow.test.cjs
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '..');
let now = Date.now();
class Clock extends Date { static now() { return now; } }
const records = new Map();
class RedisClient {
    isConfigured() { return true; }
    async get(key) { return records.get(key); }
    async set(key, value) { records.set(key, structuredClone(value)); }
    async setEx(key, ttl, value) { assert(ttl > 0 && ttl <= 300); await this.set(key, value); }
    async del(key) { records.delete(key); }
}
const hashCredential = value => crypto.createHash('sha256').update(value).digest('hex');
let verifications = 0;
function load(name, source) {
    const module = { exports: {} };
    vm.runInNewContext(source ?? fs.readFileSync(path.join(root, 'api', name), 'utf8'), {
        module, exports: module.exports, Buffer, Date: Clock, console: { log() {} },
        process: { env: { NOVAX_GATEWAY_SECRET: 'test-only-secret', LINKVERTISE_AUTH_TOKEN: 'test-only-linkvertise' }, cwd: () => root },
        __dirname: path.join(root, 'api'),
        require(id) {
            if (id === './_redis.js') return { RedisClient, hashCredential };
            if (id === './_cookies.js') return require('../api/_cookies.js');
            if (id === 'fs') return { existsSync: () => true, statSync: () => ({ size: 4 }), createReadStream: () => ({ pipe: res => res.end('test') }) };
            return require(id);
        },
        fetch: async (_url, options) => {
            verifications++;
            const valid = JSON.parse(options.body).hash === 'verified-test-hash';
            return { ok: valid, status: valid ? 200 : 403, text: async () => valid ? 'TRUE' : 'FALSE' };
        }
    }, { filename: name });
    return module.exports;
}
const handlers = Object.fromEntries(['token', 'pair-start', 'pair-approve', 'pair-claim', 'download'].map(name => [name, load(name + '.js')]));
async function call(name, body = {}, cookie = '', query = {}) {
    const res = { code: 200, headers: {}, data: null,
        setHeader(k,v) { this.headers[k.toLowerCase()] = v; },
        status(n) { this.code = n; return this; },
        json(v) { this.data = v; return this; }, send(v) { this.data = v; return this; },
        writeHead(n, h) { this.code = n; Object.entries(h).forEach(([k,v]) => this.setHeader(k,v)); },
        end(v) { this.data = v; }
    };
    await handlers[name]({ method: name === 'download' ? 'GET' : 'POST', body, query, headers: { cookie } }, res);
    return res;
}
function script(page) {
    return fs.readFileSync(path.join(root, page), 'utf8').match(/<script>([\s\S]*?)<\/script>/)[1];
}
function browser({ search = '', cookie = '', referrer = '', storage = new Map(), blockedStorage = false, userAgent = 'desktop Chrome' } = {}) {
    const elements = new Map();
    const timers = [];
    const downloads = [];
    const b = { cookie, requests: 0, elements, timers, downloads };
    const context = {
        URLSearchParams, Date: Clock, navigator: { userAgent },
        window: { location: { search } },
        document: { referrer, addEventListener() {},
            getElementById(id) { if (!elements.has(id)) elements.set(id, { style: {} }); return elements.get(id); },
            createElement() { return { setAttribute() {}, click() { downloads.push(this.href); } }; },
            body: { appendChild() {}, removeChild() {} }
        },
        sessionStorage: {
            getItem(k) { if (blockedStorage) throw new Error('SecurityError'); return storage.get(k) ?? null; },
            setItem(k,v) { if (blockedStorage) throw new Error('SecurityError'); storage.set(k,v); },
            removeItem(k) { storage.delete(k); }
        },
        setTimeout() {}, setInterval(fn) { timers.push(fn); return timers.length; }, clearInterval() {},
        fetch: async (url, options) => {
            assert.equal(options.credentials, 'same-origin');
            assert(url.startsWith('/api/'));
            b.requests++;
            const response = await call(url.slice(5), JSON.parse(options.body), b.cookie);
            if (response.headers['set-cookie']) b.cookie = response.headers['set-cookie'].split(';')[0];
            return { ok: response.code === 200, json: async () => response.data };
        }
    };
    b.context = vm.createContext(context);
    vm.runInContext(script('download.html'), b.context);
    b.run = code => vm.runInContext(code, b.context);
    return b;
}
async function download(endpoint) {
    return call('download', {}, '', Object.fromEntries(new URL(endpoint, 'https://getnovaxv2.vercel.app').searchParams));
}
(async () => {
    for (const userAgent of ['desktop Chrome', 'desktop Edge', 'mobile Chrome']) {
        const storage = new Map();
        const start = browser({ userAgent, storage });
        start.run('startLinkvertiseStep()');
        // Mobile-style same-tab return versus desktop-style new-tab/referrer loss.
        const mobile = userAgent.startsWith('mobile');
        const returned = browser({ userAgent, search: '?hash=verified-test-hash',
            storage: mobile ? storage : new Map(), referrer: mobile ? 'https://linkvertise.com/' : '' });
        await returned.run('initGateway()');
        assert.equal(returned.elements.get('stateTitle').innerText, 'Linkvertise Step Completed');
        assert(returned.cookie.startsWith('novax_lv_session='));
        await returned.run('triggerSecureDownload()');
        assert.equal((await download(returned.downloads[0])).code, 200);

        const before = verifications;
        const reopened = browser({ userAgent, cookie: returned.cookie, blockedStorage: true });
        await reopened.run('initGateway()');
        assert.equal(reopened.elements.get('stateTitle').innerText, 'Linkvertise Step Completed');
        assert.equal(verifications, before); // Cookie alone is verified server-side.
        await reopened.run('triggerSecureDownload()');
        const oldEndpoint = reopened.downloads[0];
        now += 181000;
        assert.equal((await download(oldEndpoint)).code, 302);
        await reopened.run('triggerSecureDownload()');
        assert.notEqual(reopened.downloads[1], oldEndpoint);
        assert.equal((await download(reopened.downloads[1])).code, 200);

        const pair = (await call('pair-start')).data;
        assert.equal((await call('pair-claim', { pairId: pair.pairId, claimSecret: pair.claimSecret })).code, 202);
        // Pair page runs in a separate browser tab with the same host-only cookie.
        reopened.context.window.location.search = '?code=' + pair.pairId;
        vm.runInContext(script('pair.html'), reopened.context);
        reopened.cookie = 'unrelated=%E0%A4%A; ' + returned.cookie;
        await vm.runInContext('approvePairing()', reopened.context);
        assert.equal(reopened.elements.get('statusTitle').innerText, 'Connection Approved!');
        assert.equal((await call('pair-claim', { pairId: pair.pairId, claimSecret: 'wrong' })).code, 403);
        const claim = await call('pair-claim', { pairId: pair.pairId, claimSecret: pair.claimSecret });
        assert.equal(claim.code, 200);
        assert.equal(claim.data.installationCredential.length, 64);
        assert.equal((await call('pair-claim', { pairId: pair.pairId, claimSecret: pair.claimSecret })).code, 404);
        assert.equal((await call('token', {}, 'unrelated=%E0%A4%A; ' + returned.cookie)).code, 200);
        now += 120000;
        assert.equal((await call('token', {}, returned.cookie)).code, 403);
        assert.equal((await call('pair-approve', { pairId: pair.pairId }, returned.cookie)).code, 403);
        console.log(`PASS ${userAgent}: return, cookie reuse, expired-token renewal, pairing and expiry`);
    }
    const auth = await call('token', { hash: 'verified-test-hash' });
    assert.match(auth.headers['set-cookie'], /Path=\/; Max-Age=300; HttpOnly; Secure; SameSite=Lax$/);
    assert(!auth.headers['set-cookie'].includes('Domain='));
    const cookie = auth.headers['set-cookie'].split(';')[0];
    const pair = (await call('pair-start')).data;
    records.get('pair:' + pair.pairId).expiresAt = now - 1;
    assert.equal((await call('pair-approve', { pairId: pair.pairId }, cookie)).code, 403);
    assert.equal((await call('pair-claim', { pairId: pair.pairId, claimSecret: pair.claimSecret })).code, 403);
    assert.equal((await call('token', { hash: 'forged' })).code, 403);
    assert.equal((await call('token', {}, 'novax_lv_session=forged')).code, 403);
    assert.equal((await download(auth.data.downloadEndpoint + 'tampered')).code, 302);
    const forged = browser({ search: '?unlocked=true&token=forged' });
    await forged.run('initGateway()');
    assert.equal(forged.downloads.length, 0);
    const middlewareSource = fs.readFileSync(path.join(root, 'middleware.js'), 'utf8')
        .replace('export const config', 'const config').replace('export default function middleware', 'function middleware');
    const middleware = vm.runInNewContext(middlewareSource + '\nmiddleware', { URL, Response });
    assert.equal(middleware({ url: 'https://getnovaxv2.vercel.app/downloads/NovaX_Setup.exe' }).status, 302);
    const token = new URL(auth.data.downloadEndpoint, 'https://getnovaxv2.vercel.app').searchParams.get('token');
    assert.equal(middleware({ url: 'https://getnovaxv2.vercel.app/downloads/NovaX_Setup.exe?token=' + token }), undefined);
    assert.equal((await download(auth.data.downloadEndpoint)).code, 200);
    console.log('PASS: cookie flags, missing/invalid/expired authorization, HMAC tamper rejection, pairing expiry, middleware/gateway boundary.');
})().catch(error => { console.error(error); process.exitCode = 1; });
