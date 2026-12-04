
import { apiFetch, getToken } from "@/lib/api/client";
import { firebaseConfig, VAPID_KEY } from "./firebase";

const TOKEN_STORE = "sejily_fcm_token";

const configuredBasePath =
  process.env.NEXT_PUBLIC_BASE_PATH ?? "/Sejily";

const BASE_PATH =
  configuredBasePath === "/"
    ? ""
    : `/${configuredBasePath.replace(/^\/+|\/+$/g, "")}`;

const SERVICE_WORKER_PATH =
  `${BASE_PATH}/firebase-messaging-sw.js`;

const SERVICE_WORKER_SCOPE =
  `${BASE_PATH}/`;

export const NOTIFICATIONS_EVENT =
  "sejily:notifications-changed";

const warn = (step: string, e?: unknown) =>
  console.warn(`[push] ${step}`, e ?? "");

export type PushState =
  | "unsupported"
  | "default"
  | "granted"
  | "denied";

export type ForegroundPushPayload = {
  notification?: {
    title?: string;
    body?: string;
    image?: string;
  };
  data?: Record<string, string>;
};

export function pushState(): PushState {
  if (
    typeof window === "undefined" ||
    !("Notification" in window) ||
    !("serviceWorker" in navigator) ||
    !("PushManager" in window)
  ) {
    return "unsupported";
  }

  return Notification.permission as PushState;
}

const read = () => {
  try {
    return localStorage.getItem(TOKEN_STORE);
  } catch {
    return null;
  }
};

const write = (v: string | null) => {
  try {
    if (v) {
      localStorage.setItem(TOKEN_STORE, v);
    } else {
      localStorage.removeItem(TOKEN_STORE);
    }
  } catch {}
};

async function messaging() {
  const [
    { initializeApp, getApps, getApp },
    { getMessaging, isSupported },
  ] = await Promise.all([
    import("firebase/app"),
    import("firebase/messaging"),
  ]);

  if (!(await isSupported())) {
    return null;
  }

  const app = getApps().length
    ? getApp()
    : initializeApp(firebaseConfig);

  return getMessaging(app);
}

let registerDeviceInFlight: Promise<string | null> | null = null;

async function performPushDeviceRegistration(): Promise<string | null> {
  const m = await messaging();

  if (!m) {
    warn(
      "Firebase messaging is not supported in this browser (needs HTTPS or localhost)"
    );
    return null;
  }

  const { getToken } = await import("firebase/messaging");

  const reg = await navigator.serviceWorker.register(
    SERVICE_WORKER_PATH,
    {
      scope: SERVICE_WORKER_SCOPE,
    }
  );

  await navigator.serviceWorker.ready;

  const token = await getToken(m, {
    vapidKey: VAPID_KEY,
    serviceWorkerRegistration: reg,
  });

  if (!token) {
    warn(
      "Firebase returned no token (check notification permission / VAPID key)"
    );
    return null;
  }

  if (read() === token) {
    return token;
  }

  await apiFetch("/api/devices", {
    method: "POST",
    body: {
      token,
      platform: "web",
    },
  });

  write(token);

  return token;
}

async function registerPushDevice(): Promise<string | null> {
  if (registerDeviceInFlight) {
    return registerDeviceInFlight;
  }

  const request = performPushDeviceRegistration();
  registerDeviceInFlight = request;

  try {
    return await request;
  } finally {
    if (registerDeviceInFlight === request) {
      registerDeviceInFlight = null;
    }
  }
}

export async function enablePush(): Promise<PushState> {
  if (pushState() === "unsupported") {
    return "unsupported";
  }

  const permission = await Notification.requestPermission();

  if (permission === "granted") {
    try {
      await registerPushDevice();
    } catch (e) {
      warn("registering the push device failed", e);
    }
  }

  return permission as PushState;
}

export async function refreshPush(): Promise<void> {
  if (pushState() !== "granted") {
    return;
  }

  try {
    await registerPushDevice();
  } catch (e) {
    warn("re-registering the push device failed", e);
  }
}

export async function removePushDeviceFromBackend(): Promise<boolean> {
  const deviceToken = read();

  if (!deviceToken) return true;

  if (!getToken()) {
    warn("cannot remove the push device from the backend because no login token is available");
    return false;
  }

  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 5000);

  try {
    await apiFetch<void>(
      `/api/devices/${encodeURIComponent(deviceToken)}`,
      {
        method: "DELETE",
        signal: controller.signal,
      }
    );
    return true;
  } catch (e) {
    warn("removing the push device from the backend failed", e);
    return false;
  } finally {
    clearTimeout(timeout);
  }
}

export async function clearLocalPushToken(): Promise<void> {
  try {
    const m = await messaging();

    if (m) {
      await (
        await import("firebase/messaging")
      ).deleteToken(m);
    }
  } catch (e) {
    warn("deleting the local Firebase token failed", e);
  } finally {
    write(null);
  }
}

export async function disablePush(): Promise<boolean> {
  const removedFromBackend = await removePushDeviceFromBackend();
  await clearLocalPushToken();
  return removedFromBackend;
}

export async function showForegroundNotification(
  payload: ForegroundPushPayload
): Promise<void> {
  if (pushState() !== "granted") {
    return;
  }

  try {
    const registration =
      await navigator.serviceWorker.ready;

    const data = payload.data ?? {};

    const title =
      payload.notification?.title?.trim() ||
      data.title?.trim() ||
      data.notificationTitle?.trim() ||
      "سجلّي";

    const body =
      payload.notification?.body?.trim() ||
      data.body?.trim() ||
      data.notificationBody?.trim() ||
      "لديك إشعار جديد";

    const notificationId =
      data.notificationId ||
      data.NotificationId ||
      data.notificationID ||
      null;

    const requestId =
      data.requestId ||
      data.RequestId ||
      data.requestID ||
      data.accessRequestId ||
      data.AccessRequestId ||
      null;

    await registration.showNotification(title, {
      body,
      icon: new URL(
        "logo-192.png",
        registration.scope
      ).toString(),

      badge: new URL(
        "notification-badge.png",
        registration.scope
      ).toString(),

      dir: "rtl",
      lang: "ar",

      data: {
        ...data,
        notificationId,
        requestId,
      },
    });
  } catch (e) {
    warn(
      "showing the foreground browser notification failed",
      e
    );
  }
}

export async function listenForeground(
  cb: (payload: ForegroundPushPayload) => void
): Promise<() => void> {
  try {
    const m = await messaging();

    if (!m) {
      return () => {};
    }

    const { onMessage } = await import("firebase/messaging");

    return onMessage(m, (payload) => cb(payload));
  } catch (e) {
    warn("listening for foreground messages failed", e);
    return () => {};
  }
}
