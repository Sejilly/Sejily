import type { AppNotification, NotificationKind } from "@/features/notifications/types";
import { apiFetch } from "./client";
import type { NotificationDto, NotificationsPageDto } from "./types";
import * as mock from "@/features/notifications/mock";

/** Set NEXT_PUBLIC_MOCK_NOTIFICATIONS=true in .env.local to preview the menu without a backend. */
const MOCK = process.env.NEXT_PUBLIC_MOCK_NOTIFICATIONS === "true";

const KIND: Record<string, NotificationKind> = {
  RequestAccepted: "accepted",
  RequestExpired: "not_accepted",
  AccessClosed: "ended",
  AccessExpired: "expired",
  AccessExtended: "extended",
  // Lab-center doctor notifications (F7)
  ExamVerificationExpired: "verification_expired",
  ExamFileRejected: "file_rejected",
};

function parseUtc(iso: string): number {
  return Date.parse(/(Z|[+-]\d{2}:?\d{2})$/.test(iso) ? iso : `${iso}Z`);
}

export function toNotification(n: NotificationDto): AppNotification {
  return {
    id: String(n.id),
    kind: KIND[n.type] ?? "other",
    title: n.title,
    body: n.body,
    createdAt: parseUtc(n.createdAt),
    read: n.isRead,
    requestId: n.requestId == null ? null : String(n.requestId),
    submissionId: n.submissionId == null ? null : String(n.submissionId),
    examFileId: n.examFileId == null ? null : String(n.examFileId),
  };
}

export async function listNotifications(
  cursor?: string | null,
  limit = 20,
): Promise<{ items: AppNotification[]; nextCursor: string | null }> {
  if (MOCK) return mock.list();
  const qs = new URLSearchParams({ limit: String(limit) });
  if (cursor) qs.set("cursor", cursor);
  const page = await apiFetch<NotificationsPageDto>(`/api/notifications?${qs}`);
  return { items: page.items.map(toNotification), nextCursor: page.nextCursor };
}

export async function listExtendedRequestIds(): Promise<Set<string>> {
  const ids = new Set<string>();
  let cursor: string | null = null;
  for (let page = 0; page < 3; page++) {
    const res: { items: AppNotification[]; nextCursor: string | null } = await listNotifications(cursor, 20);
    for (const n of res.items) if (n.kind === "extended" && n.requestId) ids.add(n.requestId);
    if (!res.nextCursor) break;
    cursor = res.nextCursor;
  }
  return ids;
}

export async function getUnreadCount(): Promise<number> {
  if (MOCK) return mock.unreadCount();
  const r = await apiFetch<{ count: number }>("/api/notifications/unread-count");
  return r.count;
}

export async function markRead(id: string): Promise<void> {
  if (MOCK) return mock.read(id);
  await apiFetch(`/api/notifications/${encodeURIComponent(id)}/read`, { method: "POST" });
}

export async function markAllRead(): Promise<void> {
  if (MOCK) return mock.readAll();
  await apiFetch("/api/notifications/read-all", { method: "POST" });
}
