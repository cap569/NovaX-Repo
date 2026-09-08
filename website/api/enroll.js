const crypto = require('crypto');
const { RedisClient, hashCredential } = require('./_redis.js');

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

    // Extract enrollment token from body or headers
    let rawEnrollmentToken = '';
    if (req.body && typeof req.body === 'object' && req.body.enrollmentToken) {
        rawEnrollmentToken = req.body.enrollmentToken;
    } else if (req.headers['x-enrollment-token']) {
        rawEnrollmentToken = req.headers['x-enrollment-token'];
    }

    if (!rawEnrollmentToken || typeof rawEnrollmentToken !== 'string' || rawEnrollmentToken.trim() === '') {
        return res.status(403).json({
            success: false,
            error: 'Missing enrollment token.'
        });
    }

    const enrollHash = hashCredential(rawEnrollmentToken.trim());
    const redisKey = `install-enroll:${enrollHash}`;

    try {
        const rawRecord = await redis.get(redisKey);
        if (!rawRecord) {
            return res.status(403).json({
                success: false,
                error: 'Enrollment token is invalid or expired.'
            });
        }

        const record = typeof rawRecord === 'string' ? JSON.parse(rawRecord) : rawRecord;
        if (record.used === true || (record.expiresAt && Date.now() > record.expiresAt)) {
            await redis.del(redisKey);
            return res.status(403).json({
                success: false,
                error: 'Enrollment token has already been consumed or expired.'
            });
        }

        // Consume / delete the one-time enrollment token atomically
        await redis.del(redisKey);

        // Generate 32-byte cryptographically random installation credential
        const rawInstallationCredential = crypto.randomBytes(32).toString('hex');
        const installCredHash = hashCredential(rawInstallationCredential);

        const installRecord = {
            createdAt: Date.now(),
            lastUsedAt: null,
            revoked: false
        };

        // Store hash in Redis (never store raw credential)
        await redis.set(`installation:${installCredHash}`, installRecord);

        return res.status(200).json({
            success: true,
            installationCredential: rawInstallationCredential
        });
    } catch (err) {
        return res.status(500).json({ success: false, error: 'Failed to complete installation enrollment.' });
    }
};
