import type { AppNotification } from "./types";

function counted(n: number, one: string, two: string, few: string, many: string) {
  if (n === 1) return one;
  if (n === 2) return two;
  if (n >= 3 && n <= 10) return `${n} ${few}`;
  return `${n} ${many}`;
}

const minutes = (n: number) => counted(n, "دقيقة", "دقيقتين", "دقائق", "دقيقة");
const hours = (n: number) => counted(n, "ساعة", "ساعتين", "ساعات", "ساعة");
const days = (n: number) => counted(n, "يوم", "يومين", "أيام", "يوم");

export function relativeTime(createdAt: number, now = Date.now()) {
  const mins = Math.max(0, Math.floor((now - createdAt) / 6e4));
  if (mins < 1) return "الآن";
  if (mins < 60) return `منذ ${minutes(mins)}`;
  const h = Math.floor(mins / 60);
  if (h < 24) return `منذ ${hours(h)}`;
  const d = Math.floor(h / 24);
  const restH = h % 24;
  if (d < 2) return restH ? `منذ يوم و${hours(restH)}` : "منذ يوم";
  return `منذ ${days(d)}`;
}

export type NotificationGroup = { label: string; items: AppNotification[] };

export function groupNotifications(list: AppNotification[], now = Date.now()): NotificationGroup[] {
  const sorted = [...list].sort((a, b) => b.createdAt - a.createdAt);
  const buckets: NotificationGroup[] = [
    { label: "اليوم", items: [] },
    { label: "أمس", items: [] },
    { label: "الأسبوع الماضي", items: [] },
  ];
  for (const n of sorted) {
    const h = (now - n.createdAt) / 36e5;
    buckets[h < 24 ? 0 : h < 48 ? 1 : 2].items.push(n);
  }
  return buckets.filter((b) => b.items.length > 0);
}
