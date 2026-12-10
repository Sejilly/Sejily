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

  const submissionId = firstValue(
    notificationData.submissionId,
    notificationData.SubmissionId,
    notificationData.submissionID,
    nestedData.submissionId,
    nestedData.SubmissionId,
    nestedData.submissionID,
    fcmData.submissionId,
    fcmData.SubmissionId,
    fcmData.submissionID
  );

  const examFileId = firstValue(
    notificationData.examFileId,
    notificationData.ExamFileId,
    notificationData.examFileID,
    nestedData.examFileId,
    nestedData.ExamFileId,
    nestedData.examFileID,
    fcmData.examFileId,
    fcmData.ExamFileId,
    fcmData.examFileID
  );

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

  let targetUrl;
  if (submissionId) {
    // Lab-center doctor notifications: open the submission (and the file) in the history page.
    targetUrl = new URL("lab-results/", appBase);
    targetUrl.searchParams.set("fromPush", "1");
    targetUrl.searchParams.set("submission", submissionId);

    if (examFileId) {
      targetUrl.searchParams.set("file", examFileId);
    }

    if (notificationId) {
      targetUrl.searchParams.set("notificationId", notificationId);
    }
  } else {
    targetUrl = new URL("dashboard/access/", appBase);
    targetUrl.searchParams.set("fromPush", "1");

    if (requestId) {
      targetUrl.searchParams.set("request", requestId);
    }

    if (notificationId) {
      targetUrl.searchParams.set("notificationId", notificationId);
    }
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
        submissionId: firstValue(
          data.submissionId,
          data.SubmissionId,
          data.submissionID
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

  const submissionId = firstValue(
    data.submissionId,
    data.SubmissionId,
    data.submissionID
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
      submissionId,
    },
  });
});