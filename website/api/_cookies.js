// A malformed unrelated cookie must not invalidate the authorization cookie.
function parseCookies(header) {
    const cookies = Object.create(null);
    if (typeof header !== 'string') return cookies;
    for (const part of header.split(';')) {
        const separator = part.indexOf('=');
        if (separator < 0) continue;
        const name = part.slice(0, separator).trim();
        try { cookies[name] = decodeURIComponent(part.slice(separator + 1).trim()); }
        catch { /* Ignore only this malformed value; never treat it as authorization. */ }
    }
    return cookies;
}

module.exports = { parseCookies };
