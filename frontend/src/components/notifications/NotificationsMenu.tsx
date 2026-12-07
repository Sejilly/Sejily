"use client";

import { useCallback, useEffect, useMemo, useRef, useState, type ComponentType } from "react";
import { useRouter } from "next/navigation";
import { LuBell } from "react-icons/lu";
import {
  AlarmClockPlusIcon,
  BanIcon,
  CalendarClockIcon,
  ShieldCheckIcon,
  TimerOffIcon,
} from "@/components/icons";
import { groupNotifications, relativeTime } from "@/features/notifications/format";
import type { AppNotification, NotificationKind } from "@/features/notifications/types";
import { getUnreadCount, listNotifications, markAllRead, markRead } from "@/lib/api/notifications";
import { NOTIFICATIONS_EVENT } from "@/lib/push/webPush";
import { DATA_CHANGED_EVENT } from "@/lib/hooks/useAutoRefresh";
import { cn } from "@/lib/cn";
import { ROUTES } from "@/lib/routes";

const POLL_MS = 45_000;
const VIEW_HINT = "اضغط للعرض...";

const VISUAL: Record<
  NotificationKind,
  { icon: ComponentType<{ className?: string }>; wrap: string; color: string }
> = {
  accepted: { icon: ShieldCheckIcon, wrap: "bg-[#EFF8F5]", color: "text-[#059669]" },
  not_accepted: { icon: TimerOffIcon, wrap: "bg-[#F1F5F9]", color: "text-[#64748B]" },
  ended: { icon: BanIcon, wrap: "bg-[#FEF2F2]", color: "text-[#DC2626]" },
  expired: { icon: CalendarClockIcon, wrap: "bg-[#FFFBEB]", color: "text-[#F59E0B]" },
  extended: { icon: AlarmClockPlusIcon, wrap: "bg-[#F0F5F9]", color: "text-[#2B6CB0]" },
  verification_expired: { icon: CalendarClockIcon, wrap: "bg-[#FFFBEB]", color: "text-[#F59E0B]" },
  file_rejected: { icon: BanIcon, wrap: "bg-[#FEF2F2]", color: "text-[#DC2626]" },
  other: { icon: LuBell, wrap: "bg-[#F1F5F9]", color: "text-[#64748B]" },
};

function BellIcon({ badged }: { badged: boolean }) {
  return (
    <svg width="20" height="20" viewBox="0 0 20 20" fill="none" aria-hidden="true">
      {badged && (
        <mask id="sj-bell-cut" maskUnits="userSpaceOnUse" x="0" y="0" width="20" height="20">
          <rect width="20" height="20" fill="#fff" />
          <circle cx="16.67" cy="3.33" r="3.9" fill="#000" />
        </mask>
      )}
      <g mask={badged ? "url(#sj-bell-cut)" : undefined}>
        <path d="M10 1.8V3.3" stroke="#334155" strokeWidth="1.2" strokeLinecap="round" />
        <path
          d="M10 3.3C7.2 3.3 5.1 5.5 5.1 8.4V12.2C5.1 13.7 4.2 14.9 2.6 15.8C2.1 16.1 2.3 17 2.9 17H17.1C17.7 17 17.9 16.1 17.4 15.8C15.8 14.9 14.9 13.7 14.9 12.2V8.4C14.9 5.5 12.8 3.3 10 3.3Z"
          stroke="#334155"
          strokeWidth="1.2"
          strokeLinejoin="round"
        />
        <path d="M8.6 18.1H11.4A1.4 1.4 0 0 1 8.6 18.1Z" fill="#334155" />
      </g>
      {badged && <circle cx="16.67" cy="3.33" r="2.78" fill="#DC2626" />}
    </svg>
  );
}

export function NotificationsMenu() {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<AppNotification[] | null>(null);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [unread, setUnread] = useState(0);
  const [failed, setFailed] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [markingAll, setMarkingAll] = useState(false);
  const [now, setNow] = useState(0);
  const ref = useRef<HTMLDivElement>(null);
  const openRef = useRef(false);
  const lastCount = useRef(0);
  openRef.current = open;

  const refresh = useCallback(async () => {
    try {
      const page = await listNotifications();
      setItems(page.items);
      setNextCursor(page.nextCursor);
      setFailed(false);
      setNow(Date.now());
    } catch {
      setFailed(true);
      setItems((prev) => prev ?? []);
    }
  }, []);

  useEffect(() => {
    let alive = true;
    let primed = false;
    const tick = async () => {
      if (document.hidden) return;
      try {
        const count = await getUnreadCount();
        if (!alive) return;
        const grew = count > lastCount.current;
        lastCount.current = count;
        setUnread(count);
        if (grew && primed) window.dispatchEvent(new Event(DATA_CHANGED_EVENT));
        primed = true;
        if (grew && openRef.current) refresh();
      } catch {
      }
    };
    tick();
    const id = setInterval(tick, POLL_MS);
    const onVisible = () => !document.hidden && tick();
    document.addEventListener("visibilitychange", onVisible);
    window.addEventListener(NOTIFICATIONS_EVENT, tick);
    return () => {
      window.removeEventListener(NOTIFICATIONS_EVENT, tick);
      alive = false;
      clearInterval(id);
      document.removeEventListener("visibilitychange", onVisible);
    };
  }, [refresh]);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => {
      if (!ref.current?.contains(e.target as Node)) setOpen(false);
    };
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && setOpen(false);
    document.addEventListener("mousedown", onDown);
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("mousedown", onDown);
      document.removeEventListener("keydown", onKey);
    };
  }, [open]);

  const groups = useMemo(() => (items ? groupNotifications(items, now) : []), [items, now]);

  const setCount = (n: number) => {
    lastCount.current = n;
    setUnread(n);
  };

  const loadMore = async () => {
    if (!nextCursor || loadingMore) return;
    setLoadingMore(true);
    try {
      const page = await listNotifications(nextCursor);
      setItems((prev) => [...(prev ?? []), ...page.items]);
      setNextCursor(page.nextCursor);
    } catch {
    } finally {
      setLoadingMore(false);
    }
  };

  const open_ = (n: AppNotification) => {
    if (!n.read) {
      setItems((prev) => prev?.map((x) => (x.id === n.id ? { ...x, read: true } : x)) ?? prev);
      setCount(Math.max(0, lastCount.current - 1));
      markRead(n.id).catch(() => {
        // server didn't accept it: restore the unread state instead of lying to the user
        setItems((prev) => prev?.map((x) => (x.id === n.id ? { ...x, read: false } : x)) ?? prev);
        getUnreadCount().then(setCount).catch(() => {});
      });
    }
    if (n.submissionId) {
      setOpen(false);
      router.push(`${ROUTES.labResults}?submission=${encodeURIComponent(n.submissionId)}`);
    } else if (n.requestId) {
      setOpen(false);
      router.push(`${ROUTES.access}?request=${encodeURIComponent(n.requestId)}`);
    }
  };

  const hasUnread = unread > 0 || (items?.some((x) => !x.read) ?? false);

  const markAll = async () => {
    if (markingAll || !hasUnread) return;
    setMarkingAll(true);
    setItems((prev) => prev?.map((x) => (x.read ? x : { ...x, read: true })) ?? prev);
    setCount(0);
    try {
      await markAllRead();
    } catch (e) {
      console.error("markAllRead failed", e);
      refresh();
      getUnreadCount().then(setCount).catch(() => {});
    } finally {
      setMarkingAll(false);
    }
  };

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => {
          setNow(Date.now());
          if (!open) refresh();
          setOpen((o) => !o);
        }}
        aria-label={unread ? `الإشعارات (${unread} غير مقروءة)` : "الإشعارات"}
        aria-haspopup="dialog"
        aria-expanded={open}
        className="grid size-8 cursor-pointer place-items-center rounded-full border border-border-disabled transition-colors hover:bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-blue"
      >
        <BellIcon badged={unread > 0} />
      </button>

      {open && (
        <div
          role="dialog"
          aria-label="الإشعارات"
          className="sj-pop-in fixed inset-x-4 top-16 z-40 max-h-[75dvh] overflow-y-auto rounded-xl border border-border-disabled bg-white shadow-[0_0_50px_rgba(0,0,0,0.3)] sm:absolute sm:inset-x-auto sm:top-11 sm:left-0 sm:w-107.5"
        >
          {items === null ? (
            <div className="space-y-4 p-5">
              {[0, 1, 2].map((i) => (
                <div key={i} className="flex gap-3">
                  <div className="size-10 animate-pulse rounded-full bg-border-disabled" />
                  <div className="flex-1 space-y-2">
                    <div className="h-3 w-1/2 animate-pulse rounded bg-border-disabled" />
                    <div className="h-3 w-3/4 animate-pulse rounded bg-border-disabled" />
                  </div>
                </div>
              ))}
            </div>
          ) : failed && items.length === 0 ? (
            <div className="px-5 py-12 text-center text-sm text-secondary">
              <p>تعذر تحميل الإشعارات.</p>
              <button type="button" onClick={refresh} className="mt-3 font-semibold text-brand-blue">
                إعادة المحاولة
              </button>
            </div>
          ) : groups.length === 0 ? (
            <p className="px-5 py-12 text-center text-sm text-secondary">لا توجد إشعارات حالياً.</p>
          ) : (
            <div className="flex flex-col gap-8 px-5 py-6">
              <div className="flex items-center justify-between self-stretch">
                <h2 className="text-xl leading-7 font-semibold text-[#0B192C]">الإشعارات</h2>
                <button
                  type="button"
                  onClick={markAll}
                  disabled={!hasUnread || markingAll}
                  className="cursor-pointer text-xs leading-[18px] font-normal text-[#2B6CB0] transition-opacity hover:underline focus-visible:outline-2 focus-visible:outline-brand-blue disabled:cursor-default disabled:no-underline disabled:opacity-40"
                >
                  تحديد الكل كمقروء
                </button>
              </div>
              {groups.map((g) => (
                <section key={g.label} className="flex flex-col gap-5">
                  <h3 className="text-base leading-6 font-semibold text-ink">{g.label}</h3>
                  <ul className="flex flex-col">
                    {g.items.map((n) => {
                      const v = VISUAL[n.kind];
                      const Icon = v.icon;
                      const body = n.kind === "file_rejected" && !n.body.includes(VIEW_HINT) ? `${n.body}\n${VIEW_HINT}` : n.body;
                      return (
                        <li key={n.id} className="border-t-[0.5px] border-line py-4 first:border-t-0 first:pt-0 last:pb-0">
                          <button
                            type="button"
                            onClick={() => open_(n)}
                            className="flex w-full cursor-pointer items-center gap-3 text-start focus-visible:outline-2 focus-visible:outline-brand-blue"
                          >
                            <span className="flex shrink-0 items-center gap-2">
                              <span
                                className={cn("size-2 shrink-0 rounded-full", n.read ? "bg-transparent" : "bg-be-error")}
                                aria-label={n.read ? undefined : "غير مقروء"}
                              />
                              <span className={cn("grid size-10 shrink-0 place-items-center rounded-full", v.wrap)}>
                                <Icon className={cn("size-6", v.color)} />
                              </span>
                            </span>
                            <span className="flex min-w-0 flex-1 flex-col gap-1">
                              <span className="flex items-center justify-between gap-4">
                                <span className="text-sm leading-[22px] font-normal text-ink">{n.title}</span>
                                <span className="shrink-0 text-xs leading-[18px] text-secondary">
                                  {relativeTime(n.createdAt, now)}
                                </span>
                              </span>
                              <bdi dir="auto" className="block text-xs leading-[18px] text-secondary">{n.body}</bdi>
                            </span>
                          </button>
                        </li>
                      );
                    })}
                  </ul>
                </section>
              ))}
            </div>
          )}
          {items !== null && items.length > 0 && nextCursor && (
            <div className="border-t border-border-disabled px-5 py-3 text-center text-sm">
              <button type="button" onClick={loadMore} disabled={loadingMore} className="font-semibold text-brand-blue disabled:opacity-60">
                {loadingMore ? "جارٍ التحميل..." : "عرض المزيد"}
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
