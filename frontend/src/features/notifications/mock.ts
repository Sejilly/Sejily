import type { AppNotification } from "./types";

const MIN = 6e4;
const HOUR = 36e5;

/**
 * In-memory sample notifications (the lab doctor's list from the design).
 * Only used when NEXT_PUBLIC_MOCK_NOTIFICATIONS=true — see lib/api/notifications.ts.
 */
let store: AppNotification[] | null = null;

function seed(): AppNotification[] {
  const now = Date.now();
  return [
    {
      id: "m1",
      kind: "verification_expired",
      title: "انتهت مهلة التحقق",
      body: "انتهت مهلة التحقق دون رد المريض أحمد م** على ملف تحليل فيتامين د.",
      createdAt: now - 12 * MIN,
      read: false,
      requestId: null,
      submissionId: "10",
      examFileId: "10001",
    },
    {
      id: "m2",
      kind: "file_rejected",
      title: "رفض ملف فحص",
      body: "رفض المريض أحمد م** ملف تحليل فيتامين د.",
      createdAt: now - 23 * HOUR,
      read: false,
      requestId: null,
      submissionId: "10",
      examFileId: "10001",
    },
    {
      id: "m3",
      kind: "verification_expired",
      title: "انتهت مهلة التحقق",
      body: "انتهت مهلة التحقق دون رد المريض أحمد م** على ملف تحليل فيتامين د.",
      createdAt: now - 36 * HOUR,
      read: true,
      requestId: null,
      submissionId: "10",
      examFileId: null,
    },
  ];
}

const all = () => (store ??= seed());
const tick = () => new Promise((r) => setTimeout(r, 150));

export async function list() {
  await tick();
  return { items: [...all()], nextCursor: null };
}

export async function unreadCount() {
  return all().filter((n) => !n.read).length;
}

export async function read(id: string) {
  store = all().map((n) => (n.id === id ? { ...n, read: true } : n));
}

export async function readAll() {
  store = all().map((n) => ({ ...n, read: true }));
}
