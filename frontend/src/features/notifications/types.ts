export type NotificationKind =
  | "accepted"
  | "not_accepted"
  | "ended"
  | "expired"
  | "extended"
  | "verification_expired"
  | "file_rejected"
  | "other";

export type AppNotification = {
  id: string;
  kind: NotificationKind;
  title: string;
  body: string;
  createdAt: number;
  read: boolean;
  requestId: string | null;
  /** Lab-results submission this notification is about (lab doctors only; null for older notifications) */
  submissionId: string | null;
  /** The specific file inside that submission (lab doctors only; null for older notifications) */
  examFileId: string | null;
};
