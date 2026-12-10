"use client";

import { useEffect, useState } from "react";
import { LuBellRing, LuX } from "react-icons/lu";
import {
  enablePush,
  listenForeground,
  NOTIFICATIONS_EVENT,
  pushState,
  refreshPush,
  showForegroundNotification,
  type PushState,
} from "@/lib/push/webPush";

const DISMISS_KEY = "sejily_push_banner_dismissed";
const DEFAULT_MESSAGE = "فعّل إشعارات المتصفح لتصلك تغييرات حالة طلبات الوصول فور حدوثها، حتى لو الصفحة مقفولة.";

export function PushSetup({ message = DEFAULT_MESSAGE }: { message?: string }) {
  const [state, setState] = useState<PushState>("unsupported");
  const [dismissed, setDismissed] = useState(true);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    setState(pushState());
    try { setDismissed(sessionStorage.getItem(DISMISS_KEY) === "1"); } catch { setDismissed(false); }

    void refreshPush();

    let off = () => {};
    let alive = true;
    listenForeground((payload) => {
      window.dispatchEvent(new Event(NOTIFICATIONS_EVENT));
      void showForegroundNotification(payload);
    }).then((unsubscribe) => {
      if (alive) off = unsubscribe; else unsubscribe();
    });

    return () => { alive = false; off(); };
  }, []);

  if (state !== "default" || dismissed) return null;

  const dismiss = () => {
    setDismissed(true);
    try { sessionStorage.setItem(DISMISS_KEY, "1"); } catch {}
  };

  return (
    <div role="region" aria-label="تفعيل إشعارات المتصفح" className="mx-auto mb-4 flex w-full max-w-360 items-center gap-3 rounded-xl border border-border-disabled bg-surface px-4 py-3">
      <LuBellRing className="size-5 shrink-0 text-brand-blue" aria-hidden />
      <p className="min-w-0 flex-1 text-sm text-secondary">{message}</p>
      <button
        type="button"
        disabled={busy}
        onClick={async () => {
          setBusy(true);
          setState(await enablePush());
          setBusy(false);
        }}
        className="h-9 shrink-0 cursor-pointer rounded-lg bg-brand-green px-4 text-sm font-semibold text-white hover:bg-brand-green-hover disabled:opacity-60"
      >
        {busy ? "جارٍ التفعيل..." : "تفعيل"}
      </button>
      <button type="button" onClick={dismiss} aria-label="إخفاء" className="grid size-8 shrink-0 cursor-pointer place-items-center rounded-lg text-secondary hover:bg-white">
        <LuX className="size-4" />
      </button>
    </div>
  );
}
