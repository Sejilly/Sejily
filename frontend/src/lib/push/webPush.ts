import { apiFetch } from "@/lib/api/client";
import { firebaseConfig, VAPID_KEY } from "./firebase";

const TOKEN_STORE = "sejily_fcm_token";
const BASE_PATH = process.env.NEXT_PUBLIC_BASE_PATH ?? "";
export const NOTIFICATIONS_EVENT = "sejily:notifications-changed";

const warn = (step: string, e?: unknown) => console.warn(`[push] ${step}`, e ?? "");

export type PushState = "unsupported" | "default" | "granted" | "denied";

export function pushState(): PushState {
  if (typeof window === "undefined" || !("Notification" in window) || !("serviceWorker" in navigator) || !("PushManager" in window)) {
    return "unsupported";
  }
  return Notification.permission as PushState;
}

const read = () => {
  try { return localStorage.getItem(TOKEN_STORE); } catch { return null; }
};
const write = (v: string | null) => {
  try { v ? localStorage.setItem(TOKEN_STORE, v) : localStorage.removeItem(TOKEN_STORE); } catch {}
};

async function messaging() {
  const [{ initializeApp, getApps, getApp }, { getMessaging, isSupported }] = await Promise.all([
    import("firebase/app"),
    import("firebase/messaging"),
  ]);
  if (!(await isSupported())) return null;
  const app = getApps().length ? getApp() : initializeApp(firebaseConfig);
  return getMessaging(app);
}

async function register(): Promise<string | null> {
  const m = await messaging();
  if (!m) {
    warn("Firebase messaging is not supported in this browser (needs https or localhost)");
    return null;
  }
  const { getToken } = await import("firebase/messaging");
  const reg = await navigator.serviceWorker.register(`${BASE_PATH}/firebase-messaging-sw.js`);
  await navigator.serviceWorker.ready;
  const token = await getToken(m, { vapidKey: VAPID_KEY, serviceWorkerRegistration: reg });
  if (!token) {
    warn("Firebase returned no token (check notification permission / VAPID key)");
    return null;
  }
  await apiFetch("/api/devices", { method: "POST", body: { token, platform: "web" } });
  write(token);
  return token;
}

export async function enablePush(): Promise<PushState> {
  if (pushState() === "unsupported") return "unsupported";
  const permission = await Notification.requestPermission();
  if (permission === "granted") {
    try { await register(); } catch (e) { warn("registering the device failed", e); }
  }
  return permission as PushState;
}

export async function refreshPush(): Promise<void> {
  if (pushState() !== "granted") return;
  try { await register(); } catch (e) { warn("re-registering the device failed", e); }
}

export async function disablePush(): Promise<void> {
  const token = read();
  write(null);
  if (!token) return;
  try { await apiFetch(`/api/devices/${encodeURIComponent(token)}`, { method: "DELETE" }); } catch {}
  try {
    const m = await messaging();
    if (m) await (await import("firebase/messaging")).deleteToken(m);
  } catch {}
}

export async function listenForeground(cb: () => void): Promise<() => void> {
  try {
    const m = await messaging();
    if (!m) return () => {};
    const { onMessage } = await import("firebase/messaging");
    return onMessage(m, () => cb());
  } catch {
    return () => {};
  }
}