/* Service Worker for SSF2 Mod Manager Wiki (lightweight offline shell; lazy image caching). */
const CACHE_NAME = "ssf2m-wiki-20270102031910";
const IMG_CACHE = "ssf2m-wiki-images";

const PRECACHE_URLS = [
  "./",
  "./index.html",
  "./site.css",
  "./md.js",
  "./app.js",
  "./content.js",
  "./ssf2m.png",
  "./icon-192.png",
  "./icon-512.png",
  "./manifest.json"
];

self.addEventListener("install", (event) => {
  event.waitUntil(
    caches.open(CACHE_NAME).then((cache) => cache.addAll(PRECACHE_URLS))
  );
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((keys) =>
        Promise.all(
          keys
            .filter((key) => key.startsWith("ssf2m-wiki-") && key !== CACHE_NAME && key !== IMG_CACHE)
            .map((key) => caches.delete(key))
        )
      )
      .then(() => self.clients.claim())
  );
});

self.addEventListener("message", (event) => {
  if (event.data && event.data.type === "SKIP_WAITING") {
    self.skipWaiting();
  }
});

self.addEventListener("fetch", (event) => {
  const { request } = event;
  if (request.method !== "GET") return;

  const url = new URL(request.url);
  if (url.protocol !== "http:" && url.protocol !== "https:") return;
  if (url.origin !== self.location.origin) return;

  const scopePath = new URL(self.registration.scope).pathname;
  const relPath = url.pathname.startsWith(scopePath)
    ? url.pathname.slice(scopePath.length)
    : url.pathname.replace(/^\/+/, "");

  // Lazy runtime cache for images/* (never precached upfront)
  if (relPath.startsWith("images/")) {
    event.respondWith(
      caches.open(IMG_CACHE).then((imgCache) =>
        imgCache.match(request).then((cached) => {
          if (cached) return cached;
          return fetch(request)
            .then((response) => {
              if (response && response.status === 200 && response.type === "basic") {
                imgCache.put(request, response.clone()).catch(() => {});
              }
              return response;
            })
            .catch(() => new Response("", { status: 504, statusText: "Offline" }));
        })
      )
    );
    return;
  }

  // Core app shell & HTML navigations: network-first with cache fallback
  const canonicalUrl = url.origin + url.pathname;
  event.respondWith(
    fetch(request)
      .then((response) => {
        if (response && response.status === 200 && response.type === "basic") {
          const copy = response.clone();
          caches.open(CACHE_NAME).then((cache) => cache.put(canonicalUrl, copy)).catch(() => {});
        }
        return response;
      })
      .catch(() =>
        caches.match(request, { ignoreSearch: true }).then((cached) => {
          if (cached) return cached;
          if (request.mode === "navigate" || /\.html$/i.test(url.pathname)) {
            return caches.match("./index.html").then((fallback) => fallback || caches.match("./"));
          }
          return new Response("Offline", { status: 503, statusText: "Offline" });
        })
      )
  );
});
