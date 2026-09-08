const crypto = require('crypto');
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

function generateSignedToken(resource, secret) {
    const version = 'v1';
    const issuedAt = Date.now();
    const expiresAt = issuedAt + (180 * 1000); // 3 minutes validity
    const nonce = crypto.randomBytes(16).toString('hex');

    const payload = `${version}.${issuedAt}.${expiresAt}.${resource}.${nonce}`;
    const signature = crypto.createHmac('sha256', secret).update(payload).digest('hex');

    return {
        token: `${payload}.${signature}`,
        expiresAt
    };
}

async function verifyLinkvertiseAntiBypass(visitorHash) {
    const authToken = process.env.LINKVERTISE_AUTH_TOKEN;
    if (!authToken || typeof authToken !== 'string' || authToken.trim() === '') {
        return {
            valid: false,
            status: 500,
            reason: 'Server configuration error: LINKVERTISE_AUTH_TOKEN is not configured.'
        };
    }

    if (!visitorHash || typeof visitorHash !== 'string' || visitorHash.trim() === '') {
        return {
            valid: false,
            status: 403,
            reason: 'Missing or empty Linkvertise verification hash.'
        };
    }

    try {
        const payload = JSON.stringify({
            token: authToken.trim(),
            hash: visitorHash.trim()
        });

        const resp = await fetch(
            'https://publisher.linkvertise.com/api/v1/anti_bypassing',
            {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Accept': 'application/json'
                },
                body: payload
            }
        );

        console.log(`[Linkvertise AntiBypass] HTTP status: ${resp.status}`);

        const rawText = await resp.text();

        if (!resp.ok) {
            console.log(`[Linkvertise AntiBypass] interpreted: FAILURE`);
            return {
                valid: false,
                status: 403,
                reason: 'Linkvertise Anti-Bypass verification failed.'
            };
        }

        const trimmed = rawText.trim();
        let data = null;
        try {
            data = JSON.parse(rawText);
        } catch { }

        const isSuccess = trimmed === 'TRUE' || trimmed === 'true' || 
            (data && (data.status === true || data.status === 'SUCCESS' || data.status === 'success' || data.status === 200 || data.success === true));

        if (isSuccess) {
            console.log(`[Linkvertise AntiBypass] interpreted: SUCCESS`);
            return { valid: true };
        }

        console.log(`[Linkvertise AntiBypass] interpreted: FAILURE`);
        return {
            valid: false,
            status: 403,
            reason: 'Linkvertise Anti-Bypass verification failed.'
        };
    } catch (err) {
        console.log(`[Linkvertise AntiBypass] interpreted: FAILURE`);
        return {
            valid: false,
            status: 500,
            reason: 'Linkvertise Anti-Bypass verification failed.'
        };
    }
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

    const SECRET_KEY = process.env.NOVAX_GATEWAY_SECRET;
    if (!SECRET_KEY || typeof SECRET_KEY !== 'string' || SECRET_KEY.trim() === '') {
        return res.status(500).json({
            success: false,
            error: 'Server configuration error: Gateway secret is not set.'
        });
    }

    let resource = 'setup';
    if (req.body && typeof req.body === 'object' && req.body.resource) {
        resource = req.body.resource;
    } else if (req.query && req.query.resource) {
        resource = req.query.resource;
    }

    const ALLOWED_RESOURCES = ['setup', 'zip'];
    if (!ALLOWED_RESOURCES.includes(resource)) {
        return res.status(400).json({
            success: false,
            error: 'Invalid resource requested. Allowed: setup, zip.'
        });
    }

    // 1. Check for existing valid server-side session from novax_lv_session cookie
    let isSessionValid = false;
    const redis = new RedisClient();

    if (redis.isConfigured()) {
        try {
            const cookies = parseCookies(req.headers['cookie']);
            const rawSessionId = cookies['novax_lv_session'];
            if (rawSessionId && typeof rawSessionId === 'string' && rawSessionId.trim() !== '') {
                const sessionHash = hashCredential(rawSessionId.trim());
                if (sessionHash) {
                    const sessionRecordRaw = await redis.get(`session:${sessionHash}`);
                    if (sessionRecordRaw) {
                        const sessionRecord = typeof sessionRecordRaw === 'string'
                            ? JSON.parse(sessionRecordRaw)
                            : sessionRecordRaw;

                        if (sessionRecord &&
                            typeof sessionRecord === 'object' &&
                            typeof sessionRecord.createdAt === 'number' &&
                            typeof sessionRecord.expiresAt === 'number' &&
                            Date.now() < sessionRecord.expiresAt) {
                            isSessionValid = true;
                        }
                    }
                }
            }
        } catch {
            isSessionValid = false;
        }
    }

    // 2. If no valid server-side session, require visitorHash and verify Linkvertise AntiBypass
    if (!isSessionValid) {
        let visitorHash = '';
        if (req.body && typeof req.body === 'object' && req.body.hash) {
            visitorHash = req.body.hash;
        } else if (req.query && req.query.hash) {
            visitorHash = req.query.hash;
        }

        const verification = await verifyLinkvertiseAntiBypass(visitorHash);
        if (!verification.valid) {
            return res.status(verification.status || 403).json({
                success: false,
                error: verification.reason || 'Verification denied.'
            });
        }
    }

    try {
        const { token, expiresAt } = generateSignedToken(resource, SECRET_KEY);

        // After a fresh successful Linkvertise verification, create server-side session and set cookie
        if (!isSessionValid && redis.isConfigured()) {
            const rawSessionId = crypto.randomBytes(32).toString('hex');
            const sessionHash = hashCredential(rawSessionId);
            const sessionRecord = {
                createdAt: Date.now(),
                expiresAt: Date.now() + (300 * 1000), // 5 min TTL
                used: false
            };
            await redis.setEx(`session:${sessionHash}`, 300, sessionRecord);

            // Set HttpOnly + Secure + SameSite=Lax cookie
            res.setHeader('Set-Cookie', `novax_lv_session=${rawSessionId}; Path=/; Max-Age=300; HttpOnly; Secure; SameSite=Lax`);
        }

        return res.status(200).json({
            success: true,
            token: token,
            resource: resource,
            expiresAt: expiresAt,
            downloadEndpoint: `/api/download?file=${encodeURIComponent(resource)}&token=${encodeURIComponent(token)}`
        });
    } catch (err) {
        return res.status(500).json({ success: false, error: 'Failed to generate authorization tokens.' });
    }
};
