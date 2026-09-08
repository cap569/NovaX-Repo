const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

// Explicit resource to binary filename mapping
const RESOURCE_MAP = {
    'setup': 'NovaX_Setup.exe',
    'zip': 'NovaX_Latest.zip'
};

function verifyToken(token, requestedResource, secret) {
    if (!token || typeof token !== 'string') return { valid: false, reason: 'Missing or invalid token format' };
    if (!secret || typeof secret !== 'string' || secret.trim() === '') return { valid: false, reason: 'Gateway secret unconfigured' };

    const parts = token.split('.');
    if (parts.length !== 6) return { valid: false, reason: 'Malformed token structure' };

    const [version, iatStr, expStr, tokenResource, nonce, sigHex] = parts;

    // 1. Version check
    if (version !== 'v1') {
        return { valid: false, reason: 'Unsupported token version' };
    }

    // 2. Resource check against allowlist and match with requested resource
    if (!RESOURCE_MAP[tokenResource] || tokenResource !== requestedResource) {
        return { valid: false, reason: 'Resource authorization mismatch' };
    }

    // 3. Timestamp validation
    const now = Date.now();
    const iat = parseInt(iatStr, 10);
    const exp = parseInt(expStr, 10);

    if (isNaN(iat) || isNaN(exp)) {
        return { valid: false, reason: 'Invalid token timestamps' };
    }

    // Reject tokens issued in the future (with 30s clock skew allowance)
    if (iat > now + 30000) {
        return { valid: false, reason: 'Token issued in the future' };
    }

    // Reject expired tokens
    if (now > exp) {
        return { valid: false, reason: 'Token expired' };
    }

    // 4. Nonce validation
    if (!nonce || nonce.length < 16) {
        return { valid: false, reason: 'Invalid nonce' };
    }

    // 5. Signature verification with timing-safe comparison
    const payload = `${version}.${iatStr}.${expStr}.${tokenResource}.${nonce}`;
    const expectedSigHex = crypto.createHmac('sha256', secret).update(payload).digest('hex');

    // Signature length and buffer checks before timingSafeEqual
    if (typeof sigHex !== 'string' || sigHex.length !== expectedSigHex.length) {
        return { valid: false, reason: 'Invalid signature length' };
    }

    try {
        const sigBuf = Buffer.from(sigHex, 'hex');
        const expectedBuf = Buffer.from(expectedSigHex, 'hex');

        if (sigBuf.length !== expectedBuf.length || !crypto.timingSafeEqual(sigBuf, expectedBuf)) {
            return { valid: false, reason: 'Signature mismatch' };
        }
    } catch {
        return { valid: false, reason: 'Cryptographic comparison failure' };
    }

    return { valid: true };
}

function findBinaryPath(filename) {
    // Prevent path traversal
    const safeFilename = path.basename(filename);

    const candidates = [
        path.join(process.cwd(), 'downloads', safeFilename),
        path.join(process.cwd(), 'website', 'downloads', safeFilename),
        path.join(__dirname, '..', 'downloads', safeFilename),
        path.join(__dirname, 'downloads', safeFilename)
    ];

    for (const p of candidates) {
        if (fs.existsSync(p)) return { fullPath: p, filename: safeFilename };
    }
    return null;
}

module.exports = (req, res) => {
    res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate, proxy-revalidate');
    res.setHeader('Pragma', 'no-cache');
    res.setHeader('Expires', '0');
    res.setHeader('X-Content-Type-Options', 'nosniff');

    const SECRET_KEY = process.env.NOVAX_GATEWAY_SECRET;
    if (!SECRET_KEY || typeof SECRET_KEY !== 'string' || SECRET_KEY.trim() === '') {
        return res.status(500).send('Server configuration error: Gateway secret is not set.');
    }

    // Map requested file identifier to allowlist resource key
    const rawFile = (req.query && req.query.file) ? req.query.file.toLowerCase() : 'setup';
    let resourceKey = null;

    if (rawFile === 'setup' || rawFile === 'novax_setup.exe') {
        resourceKey = 'setup';
    } else if (rawFile === 'zip' || rawFile === 'novax_latest.zip') {
        resourceKey = 'zip';
    }

    if (!resourceKey || !RESOURCE_MAP[resourceKey]) {
        return res.status(400).send('Invalid file requested.');
    }

    const token = req.query ? req.query.token : null;
    const tokenCheck = verifyToken(token, resourceKey, SECRET_KEY);

    // Final authorization authority: direct visit without valid cryptographic token is rejected
    if (!tokenCheck.valid) {
        res.writeHead(302, {
            'Location': '/download.html?error=unauthorized_direct_access',
            'X-NovaX-Guard': 'Direct access blocked. Valid authorization token required.'
        });
        return res.end();
    }

    const targetFilename = RESOURCE_MAP[resourceKey];
    const fileInfo = findBinaryPath(targetFilename);

    if (!fileInfo || !fs.existsSync(fileInfo.fullPath)) {
        return res.status(404).send('Requested binary not found on server.');
    }

    const stat = fs.statSync(fileInfo.fullPath);
    res.writeHead(200, {
        'Content-Type': 'application/octet-stream',
        'Content-Disposition': `attachment; filename="${fileInfo.filename}"`,
        'Content-Length': stat.size,
        'X-NovaX-Verified': 'true'
    });

    const readStream = fs.createReadStream(fileInfo.fullPath);
    readStream.pipe(res);
};