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

    const pairId = req.body && req.body.pairId ? req.body.pairId.trim() : '';
    const claimSecret = req.body && req.body.claimSecret ? req.body.claimSecret.trim() : '';

    if (!pairId || !claimSecret) {
        return res.status(400).json({ success: false, error: 'Missing pairId or claimSecret.' });
    }

    const pairRecordRaw = await redis.get(`pair:${pairId}`);
    if (!pairRecordRaw) {
        return res.status(404).json({ success: false, error: 'Pairing record not found or expired.' });
    }

    const pairRecord = typeof pairRecordRaw === 'string' ? JSON.parse(pairRecordRaw) : pairRecordRaw;
    if (!pairRecord || !Number.isFinite(pairRecord.expiresAt) || Date.now() >= pairRecord.expiresAt) {
        return res.status(403).json({ success: false, error: 'Pairing request expired. Please restart pairing.' });
    }

    // Verify claimSecret
    const suppliedSecretHash = hashCredential(claimSecret);
    if (suppliedSecretHash !== pairRecord.claimSecretHash) {
        return res.status(403).json({ success: false, error: 'Invalid claim secret.' });
    }

    // Check approval status
    if (!pairRecord.approved) {
        return res.status(202).json({ success: false, pending: true, error: 'Pairing pending user browser approval.' });
    }

    // Single-use: Atomically consume/delete the pairing record
    await redis.del(`pair:${pairId}`);

    try {
        // Generate high-entropy 32-byte installation credential
        const rawInstallationCredential = crypto.randomBytes(32).toString('hex');
        const installCredHash = hashCredential(rawInstallationCredential);

        const installRecord = {
            createdAt: Date.now(),
            lastUsedAt: null,
            revoked: false
        };

        // Store hash only in Redis
        await redis.set(`installation:${installCredHash}`, installRecord);

        // Return raw credential once to Setup
        return res.status(200).json({
            success: true,
            installationCredential: rawInstallationCredential
        });
    } catch (err) {
        return res.status(500).json({ success: false, error: 'Failed to issue installation credential.' });
    }
};
