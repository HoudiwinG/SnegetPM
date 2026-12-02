/* Minimal offline shell for PWA installability */
const CACHE = 'sneget-pm-v1'
const PRECACHE = ['/', '/mobile', '/manifest.webmanifest', '/favicon.svg']

self.addEventListener('install', (event) => {
  event.waitUntil(caches.open(CACHE).then((c) => c.addAll(PRECACHE)).then(() => self.skipWaiting()))
})

self.addEventListener('activate', (event) => {
  event.waitUntil(self.clients.claim())
})

self.addEventListener('fetch', (event) => {
  const req = event.request
  if (req.method !== 'GET') return
  const url = new URL(req.url)
  if (url.pathname.startsWith('/api/')) return
  event.respondWith(
    caches.match(req).then((cached) => cached || fetch(req).catch(() => caches.match('/'))),
  )
})
