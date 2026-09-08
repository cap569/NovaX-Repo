export const config = {
  matcher: ['/downloads/NovaX_Setup.exe', '/NovaX_Setup.exe', '/downloads/NovaX_Latest.zip', '/NovaX_Latest.zip']
};

export default function middleware(request) {
  const url = new URL(request.url);
  const token = url.searchParams.get('token');

  // Middleware redirects unauthenticated direct static requests to the download portal.
  // Note: Middleware is NOT the cryptographic boundary; api/download.js performs final token validation.
  if (!token || token.trim() === '') {
    return Response.redirect(new URL('/download.html?error=unauthorized_direct_access', request.url), 302);
  }
}