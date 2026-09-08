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

    try {
        const pairId = crypto.randomBytes(16).toString('hex');
        const claimSecret = crypto.randomBytes(32).toString('hex');
        const claimSecretHash = hashCredential(claimSecret);

        const record = {
            createdAt: Date.now(),
            expiresAt: Date.now() + (300 * 1000), // 5 min TTL
            claimSecretHash: claimSecretHash,
            approved: false
        };

        // Store in Redis with 5 minute TTL (300s)
        await redis.setEx(`pair:${pairId}`, 300, record);

        return res.status(200).json({
            success: true,
            pairId: pairId,
            claimSecret: claimSecret,
            expiresAt: record.expiresAt
        });
    } catch (err) {
        return res.status(500).json({ success: false, error: 'Failed to start pairing.' });
    }
};
