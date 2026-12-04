self.addEventListener("notificationclick", (event) => {
  event.stopImmediatePropagation();
  event.notification.close();

  const notificationData = event.notification.data || {};
  const fcmMessage = notificationData.FCM_MSG || {};
  const fcmData = fcmMessage.data || {};
  const nestedData = notificationData.data || {};

  const firstValue = (...values) => {
    const value = values.find(
      (item) =>
        item !== undefined &&
        item !== null &&
        String(item).trim() !== ""
    );

    return value === undefined ? null : String(value);
  };

  const requestId = firstValue(
    notificationData.requestId,
    notificationData.RequestId,
    notificationData.requestID,
    notificationData.accessRequestId,
    notificationData.AccessRequestId,

    nestedData.requestId,
    nestedData.RequestId,
    nestedData.requestID,
    nestedData.accessRequestId,
    nestedData.AccessRequestId,

    fcmData.requestId,
    fcmData.RequestId,
    fcmData.requestID,
    fcmData.accessRequestId,
    fcmData.AccessRequestId
  );

  const notificationId = firstValue(
    notificationData.notificationId,
    notificationData.NotificationId,
    notificationData.notificationID,

    nestedData.notificationId,
    nestedData.NotificationId,
    nestedData.notificationID,

    fcmData.notificationId,
    fcmData.NotificationId,
    fcmData.notificationID
  );

  const appBase = self.registration.scope;

  const targetUrl = new URL(
    "dashboard/access/",
    appBase
  );

  targetUrl.searchParams.set("fromPush", "1");

  if (requestId) {
    targetUrl.searchParams.set("request", requestId);
  }

  if (notificationId) {
    targetUrl.searchParams.set(
      "notificationId",
      notificationId
    );
  }

  event.waitUntil(
    (async () => {
      const clients = await self.clients.matchAll({
        type: "window",
        includeUncontrolled: true,
      });

      for (const client of clients) {
        if (
          client.url.startsWith(appBase) &&
          "navigate" in client
        ) {
          await client.navigate(targetUrl.toString());
          return client.focus();
        }
      }

      return self.clients.openWindow(
        targetUrl.toString()
      );
    })()
  );
});

self.addEventListener("push", (event) => {
  if (!event.data) return;

  let payload;
  try {
    payload = event.data.json();
  } catch (e) {
    return;
  }

  const notification = payload.notification || {};
  const data = payload.data || {};

  const firstValue = (...values) => {
    const value = values.find(
      (item) =>
        item !== undefined &&
        item !== null &&
        String(item).trim() !== ""
    );
    return value === undefined ? null : String(value);
  };

  const title = firstValue(
    notification.title,
    data.title,
    data.notificationTitle
  );
  if (!title && !notification.body && !data.body) return;

  event.stopImmediatePropagation();

  const body =
    firstValue(
      notification.body,
      data.body,
      data.notificationBody
    ) || "لديك إشعار جديد";

  const scope = self.registration.scope;
  const assetUrl = (filename) => new URL(filename, scope).toString();

  event.waitUntil(
    self.registration.showNotification(title || "سجلّي", {
      body,

      icon: assetUrl("logo-192.png"),
      badge: assetUrl("notification-badge.png"),

      dir: "rtl",
      lang: "ar",

      data: {
        ...data,
        notificationId: firstValue(
          data.notificationId,
          data.NotificationId,
          data.notificationID
        ),
        requestId: firstValue(
          data.requestId,
          data.RequestId,
          data.requestID,
          data.accessRequestId,
          data.AccessRequestId
        ),
      },
    })
  );
});

importScripts(
  "https://www.gstatic.com/firebasejs/10.14.1/firebase-app-compat.js"
);

importScripts(
  "https://www.gstatic.com/firebasejs/10.14.1/firebase-messaging-compat.js"
);

self.addEventListener("install", () => {
  self.skipWaiting();
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    self.clients.claim()
  );
});

firebase.initializeApp({
  apiKey: "AIzaSyAqQmOwKOm2CrJgkSG5mJhRPiXpXHAiaX0",
  authDomain: "sejily-app.firebaseapp.com",
  projectId: "sejily-app",
  storageBucket: "sejily-app.firebasestorage.app",
  messagingSenderId: "934601946958",
  appId: "1:934601946958:web:21ac2deae69128d828501f",
});

const messaging = firebase.messaging();

const getAssetUrl = (filename) =>
  new URL(
    filename,
    self.registration.scope
  ).toString();

messaging.onBackgroundMessage((payload) => {

  if (payload.notification) {
    return;
  }

  const data = payload.data || {};

  const firstValue = (...values) => {
    const value = values.find(
      (item) =>
        item !== undefined &&
        item !== null &&
        String(item).trim() !== ""
    );

    return value === undefined ? null : String(value);
  };

  const title =
    firstValue(
      data.title,
      data.notificationTitle
    ) || "سجلّي";

  const body =
    firstValue(
      data.body,
      data.notificationBody
    ) || "لديك إشعار جديد";

  const notificationId = firstValue(
    data.notificationId,
    data.NotificationId,
    data.notificationID
  );

  const requestId = firstValue(
    data.requestId,
    data.RequestId,
    data.requestID,
    data.accessRequestId,
    data.AccessRequestId
  );

  return self.registration.showNotification(title, {
    body,
    icon: getAssetUrl("logo-192.png"),
    badge: getAssetUrl("notification-badge.png"),
    dir: "rtl",
    lang: "ar",
    data: {
      ...data,
      notificationId,
      requestId,
    },
  });
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const d = event.notification.data || {};
  const fcm = d.FCM_MSG && d.FCM_MSG.data ? d.FCM_MSG.data : {};
  const requestId = d.requestId || fcm.requestId;
  const submissionId = d.submissionId || fcm.submissionId;
  const base = self.registration.scope;
   const url = submissionId
    ? base + "lab-results/?submission=" + encodeURIComponent(submissionId)
    : base + "dashboard/access" + (requestId ? "?request=" + encodeURIComponent(requestId) : "");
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