const { RedisClient, hashCredential } = require('./_redis.js');

function parseCookies(cookieHeader) {
    const list = {};
    if (!cookieHeader || typeof cookieHeader !== 'string') return list;
    cookieHeader.split(';').forEach(cookie => {
        const parts = cookie.split('=');
        if (parts.length >= 2) {
            list[parts.shift().trim()] = decodeURIComponent(parts.join('='));
        }
    });
    return list;
}

module.exports = async (req, res) => {
    res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate, proxy-revalidate');
    res.setHeader('Pragma', 'no-cache');
    res.setHeader('Expires', '0');
    res.setHeader('X-Content-Type-Options', 'nosniff');

    if (req.method !== 'POST') {
        res.setHeader('Allow', 'POST');
        return res.status(405).json({ success: false, error: 'Method Not Allowed. Use POST.' });
    }

    const redis = new RedisClient();
    if (!redis.isConfigured()) {
        return res.status(500).json({
            success: false,
            error: 'Server configuration error: Redis datastore is not configured.'
        });
    }

    // 1. Require Linkvertise-authorized HttpOnly session cookie
    const cookies = parseCookies(req.headers['cookie']);
    const rawSessionId = cookies['novax_lv_session'];

    if (!rawSessionId || typeof rawSessionId !== 'string' || rawSessionId.trim() === '') {
        return res.status(403).json({
            success: false,
            error: 'Linkvertise authorization session required. Please complete verification on the download page.'
        });
    }

    const sessionHash = hashCredential(rawSessionId.trim());
    const sessionRecordRaw = await redis.get(`session:${sessionHash}`);

    if (!sessionRecordRaw) {
        return res.status(403).json({
            success: false,
            error: 'Authorization session has expired or is invalid.'
        });
    }

    const sessionRecord = typeof sessionRecordRaw === 'string' ? JSON.parse(sessionRecordRaw) : sessionRecordRaw;
    if (!sessionRecord || (typeof sessionRecord.expiresAt === 'number' && Date.now() >= sessionRecord.expiresAt)) {
        return res.status(403).json({
            success: false,
            error: 'Authorization session has expired.'
        });
    }

    // 2. Validate pairId
    const pairId = req.body && req.body.pairId ? req.body.pairId.trim() : '';
    if (!pairId) {
        return res.status(400).json({ success: false, error: 'Missing pairId parameter.' });
    }

    const pairRecordRaw = await redis.get(`pair:${pairId}`);
    if (!pairRecordRaw) {
        return res.status(404).json({ success: false, error: 'Pairing request not found or expired.' });
    }

    const pairRecord = typeof pairRecordRaw === 'string' ? JSON.parse(pairRecordRaw) : pairRecordRaw;
    if (pairRecord.approved) {
        return res.status(200).json({ success: true, message: 'Already approved.' });
    }

    // Mark pairing as approved in Redis
    pairRecord.approved = true;
    pairRecord.approvedAt = Date.now();
    await redis.setEx(`pair:${pairId}`, 300, pairRecord);

    return res.status(200).json({
        success: true,
        message: 'Pairing successfully approved. You can return to NovaX Setup.'
    });
};
