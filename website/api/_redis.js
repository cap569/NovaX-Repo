const crypto = require('crypto');

// Upstash Redis REST API client helper
class RedisClient {
    constructor() {
        this.url = process.env.NOVAX_REDIS_KV_REST_API_URL;
        this.token = process.env.NOVAX_REDIS_KV_REST_API_TOKEN;
    }

    isConfigured() {
        return !!(this.url && this.token && typeof this.url === 'string' && typeof this.token === 'string' && this.url.trim() !== '' && this.token.trim() !== '');
    }

    async command(cmd, ...args) {
        if (!this.isConfigured()) {
            throw new Error('Redis configuration error: NOVAX_REDIS_KV_REST_API_URL or NOVAX_REDIS_KV_REST_API_TOKEN is missing.');
        }

        const endpoint = `${this.url.replace(/\/$/, '')}/${cmd}/${args.map(a => encodeURIComponent(typeof a === 'object' ? JSON.stringify(a) : a)).join('/')}`;

        const res = await fetch(endpoint, {
            method: 'GET',
            headers: {
                'Authorization': `Bearer ${this.token}`
            }
        });

        if (!res.ok) {
            const errText = await res.text().catch(() => '');
            throw new Error(`Redis request failed: ${res.status} ${errText}`);
        }

        const data = await res.json();
        return data.result;
    }

    async get(key) {
        return await this.command('get', key);
    }

    async set(key, value) {
        return await this.command('set', key, typeof value === 'string' ? value : JSON.stringify(value));
    }

    async setEx(key, seconds, value) {
        return await this.command('setex', key, seconds, typeof value === 'string' ? value : JSON.stringify(value));
    }

    async del(key) {
        return await this.command('del', key);
    }
}

function hashCredential(credential) {
    if (!credential || typeof credential !== 'string') return null;
    return crypto.createHash('sha256').update(credential).digest('hex');
}

module.exports = {
    RedisClient,
    hashCredential
};
