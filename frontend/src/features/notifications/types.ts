export type NotificationKind =
  | "accepted"
  | "not_accepted"
  | "ended"
  | "expired"
  | "extended"
  | "other";

export type AppNotification = {
  id: string;
  kind: NotificationKind;
  title: string;
  body: string;
  createdAt: number;
  read: boolean;
  requestId: string | null;
};
