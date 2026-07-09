// Single source of truth for URL resolution.
//
// Two deployment modes are supported:
// 1. Standalone/dev: VITE_API_BASE points at the backend (e.g. http://localhost:5158).
// 2. Embedded: the SPA is served by the NetAgentDevUI NuGet middleware under an
//    arbitrary path prefix. The server injects a <base href> tag; VITE_API_BASE is
//    unset and all URLs are same-origin relative to that base path.

const trimTrailingSlash = (value) => (value.endsWith('/') ? value.slice(0, -1) : value)

/**
 * Path prefix the SPA is served under, without trailing slash.
 * Root deployments (or no <base> tag) return ''.
 */
export function getBasePath() {
  if (typeof document === 'undefined') {
    return ''
  }
  const baseEl = document.querySelector('base')
  const href = baseEl?.getAttribute('href')
  if (!href) {
    return ''
  }
  try {
    const resolved = new URL(href, window.location.origin)
    return trimTrailingSlash(resolved.pathname)
  } catch {
    return ''
  }
}

/**
 * Build an absolute-or-relative API URL for a path that starts with '/',
 * e.g. apiUrl('/api/agents').
 */
export function apiUrl(path) {
  const envBase = import.meta.env.VITE_API_BASE
  if (envBase) {
    return trimTrailingSlash(envBase) + path
  }
  return getBasePath() + path
}

/** URL of the SignalR chat hub. */
export function hubUrl() {
  return apiUrl('/chathub')
}
