/* Firebase Cloud Messaging service worker: shows push notifications while the site is closed/in the background. */
importScripts("https://www.gstatic.com/firebasejs/10.14.1/firebase-app-compat.js");
importScripts("https://www.gstatic.com/firebasejs/10.14.1/firebase-messaging-compat.js");

// Take over immediately on update instead of staying "installed / waiting" until every tab is closed.
self.addEventListener("install", () => self.skipWaiting());
self.addEventListener("activate", (event) => event.waitUntil(self.clients.claim()));

firebase.initializeApp({
  apiKey: "AIzaSyAqQmOwKOm2CrJgkSG5mJhRPiXpXHAiaX0",
  authDomain: "sejily-app.firebaseapp.com",
  projectId: "sejily-app",
  storageBucket: "sejily-app.firebasestorage.app",
  messagingSenderId: "934601946958",
  appId: "1:934601946958:web:21ac2deae69128d828501f",
});

const messaging = firebase.messaging();

messaging.onBackgroundMessage((payload) => {
  if (payload.notification) return;
  const d = payload.data || {};
  self.registration.showNotification(d.title || "سجلّي", {
    body: d.body || "",
    icon: self.registration.scope + "favicon.ico", // keeps the basePath
    dir: "rtl",
    lang: "ar",
    data: d,
  });
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const d = event.notification.data || {};
  const fcm = d.FCM_MSG && d.FCM_MSG.data ? d.FCM_MSG.data : {};
  const requestId = d.requestId || fcm.requestId;
  const base = self.registration.scope; // ends with "/" and includes the basePath
  const url = base + "dashboard/access" + (requestId ? "?request=" + encodeURIComponent(requestId) : "");
  event.waitUntil(
    self.clients.matchAll({ type: "window", includeUncontrolled: true }).then((list) => {
      for (const c of list) {
        if (c.url.startsWith(base) && "focus" in c) {
          c.navigate(url);
          return c.focus();
        }
      }
      return self.clients.openWindow(url);
    }),
  );
});