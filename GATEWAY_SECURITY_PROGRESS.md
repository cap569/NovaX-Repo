# NovaX Gateway Security Patch

Status: [COMPLETED]

## FILES MODIFIED
- `website/api/token.js`
- `website/api/download.js`
- `website/middleware.js`
- `website/vercel.json`
- `website/download.html`

## SECURITY FIXES
1. **Removed Hardcoded Gateway Secrets**:
   - `NOVAX_GATEWAY_SECRET` now comes exclusively from `process.env`.
   - Fails closed with HTTP 500 if the secret is missing/unset.
2. **Hardened HMAC-SHA256 Token Format**:
   - Format: `v1.<iat>.<exp>.<resource>.<nonce>.<signature>`.
   - Payload binds version (`v1`), issued-at, short expiration (`exp`), exact resource (`setup` | `zip`), and cryptographically secure 16-byte nonce (`crypto.randomBytes(16)`).
   - Token validation enforces strict version checks, clock skew limits, non-expired timestamps, resource allowlist verification, and length/buffer-safe `crypto.timingSafeEqual()`.
3. **Download Endpoint as Final Authority**:
   - `api/download.js` validates cryptographic signatures and resource binding.
   - Strictly enforces allowlisted filenames (`setup` -> `NovaX_Setup.exe`, `zip` -> `NovaX_Latest.zip`) with `path.basename` path traversal prevention and safe streaming via `fs.createReadStream`.
4. **Eliminated User-Agent as Proof of Authentication**:
   - Removed bypass logic based solely on `NovaX-Bootstrapper` User-Agent in `api/download.js` and `middleware.js`.
5. **CORS & HTTP Method Guarding**:
   - `api/token.js` only accepts `POST` (returns `405 Method Not Allowed` for others).
   - Removed wildcard `Access-Control-Allow-Origin: *` to prefer same-origin execution.
6. **Separated Client UX from Server Authorization**:
   - `download.html` client checks (anti-bot, session delay) remain as UI/abuse friction only.
   - Misleading claims of client-side cryptography removed.
   - Final download token is issued and validated by the backend.

## TESTS ACTUALLY EXECUTED
- Test 1: Missing `NOVAX_GATEWAY_SECRET` -> Verified HTTP 500 fail-closed behavior.
- Test 2: HTTP Method Guard (`GET /api/token`) -> Verified HTTP 405 response.
- Test 3: Valid Token Generation (`POST /api/token`) -> Verified HMAC-SHA256 structure.
- Test 4: Malformed Token in `api/download.js` -> Verified safe redirection/rejection.
- Test 5: Tampered Signature in `api/download.js` -> Verified rejection.
- Test 6: Expired Token -> Verified rejection.
- Test 7: Resource Mismatch (`setup` token used for `zip`) -> Verified rejection.
- Test 8: Random `?token=abc` Query -> Verified rejection.
- Test 9: Spoofed `NovaX-Bootstrapper` User-Agent without Token -> Verified rejection.
- Test 10: JSON Syntax Verification (`vercel.json` and `version.json`) -> Verified valid JSON.

## TEST RESULTS
- 10 / 10 Tests Passed Successfully.

## VERCEL ENVIRONMENT VARIABLES REQUIRED
```env
NOVAX_GATEWAY_SECRET=<SET IN VERCEL ENVIRONMENT SETTINGS>
```
*(Do not commit or expose the real secret).*

## REMAINING LIMITATIONS
- Client-side completion of Linkvertise remains verified on the client via referrer and session challenge flow; full end-to-end cryptographic verification of external ad steps would require a third-party server-to-server webhook/callback API.
- Rate limiting is recommended to be configured at the Vercel Edge / Firewall level for distributed denial-of-service protection.

## DEPLOYMENT STEPS
1. Set `NOVAX_GATEWAY_SECRET` in Vercel project environment variables (Production & Preview).
2. Deploy the `website/` directory to Vercel.