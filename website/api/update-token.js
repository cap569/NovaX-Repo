const crypto = require('crypto');
const { RedisClient, hashCredential } = require('./_redis.js');

// Hardened token generation helper bound to resource=zip
function generateSignedToken(secret) {
    const version = 'v1';
    const issuedAt = Date.now();
    const expiresAt = issuedAt + (180 * 1000); // 3 minutes validity
    const nonce = crypto.randomBytes(16).toString('hex');
    const resource = 'zip';

    // Deterministic payload serialization: v1.issuedAt.expiresAt.resource.nonce
    const payload = `${version}.${issuedAt}.${expiresAt}.${resource}.${nonce}`;
    const signature = crypto.createHmac('sha256', secret).update(payload).digest('hex');

    return {
        token: `${payload}.${signature}`,
        expiresAt,
        resource
    };
}

// Verify Bearer installation credential against Upstash Redis
async function verifyUpdaterAuthorization(req) {
    const authHeader = req.headers['authorization'] || '';
    if (!authHeader.startsWith('Bearer ')) {
        return {
            authorized: false,
            status: 403,
            reason: 'Missing or invalid Authorization header.'
        };
    }

    const rawCredential = authHeader.substring(7).trim();
    if (!rawCredential || rawCredential.length < 16) {
        return {
            authorized: false,
            status: 403,
            reason: 'Invalid installation credential format.'
        };
    }

    const credHash = hashCredential(rawCredential);
    const redis = new RedisClient();

    if (!redis.isConfigured()) {
        return {
            authorized: false,
            status: 500,
            reason: 'Server configuration error: Redis datastore is not configured.'
        };
    }

    try {
        const rawRecord = await redis.get(`installation:${credHash}`);
        if (!rawRecord) {
            return {
                authorized: false,
                status: 403,
                reason: 'Installation credential not found or expired.'
            };
        }

        const record = typeof rawRecord === 'string' ? JSON.parse(rawRecord) : rawRecord;
        if (record.revoked === true) {
            return {
                authorized: false,
                status: 403,
                reason: 'Installation credential has been revoked.'
            };
        }

        // Update lastUsedAt timestamp asynchronously
        record.lastUsedAt = Date.now();
        await redis.set(`installation:${credHash}`, record);

        return { authorized: true };
    } catch (err) {
        return {
            authorized: false,
            status: 500,
            reason: 'Failed to verify installation credential in datastore.'
        };
    }
}

module.exports = async (req, res) => {
    // Strict cache headers
    res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate, proxy-revalidate');
    res.setHeader('Pragma', 'no-cache');
    res.setHeader('Expires', '0');
    res.setHeader('X-Content-Type-Options', 'nosniff');

    // Method guard: only POST allowed
    if (req.method !== 'POST') {
        res.setHeader('Allow', 'POST');
        return res.status(405).json({ success: false, error: 'Method Not Allowed. Use POST.' });
    }

    // Fail closed if server gateway secret is not configured
    const SECRET_KEY = process.env.NOVAX_GATEWAY_SECRET;
    if (!SECRET_KEY || typeof SECRET_KEY !== 'string' || SECRET_KEY.trim() === '') {
        return res.status(500).json({
            success: false,
            error: 'Server configuration error: Gateway secret is not set.'
        });
    }

    // Verify updater authorization via Redis
    const authCheck = await verifyUpdaterAuthorization(req);
    if (!authCheck.authorized) {
        return res.status(authCheck.status || 403).json({
            success: false,
            error: authCheck.reason || 'Updater authorization denied.'
        });
    }

    try {
        const { token, expiresAt, resource } = generateSignedToken(SECRET_KEY);
        return res.status(200).json({
            success: true,
            token: token,
            resource: resource,
            expiresAt: expiresAt,
            downloadEndpoint: `/api/download?file=zip&token=${encodeURIComponent(token)}`
        });
    } catch (err) {
        return res.status(500).json({ success: false, error: 'Failed to generate updater token.' });
    }
};
