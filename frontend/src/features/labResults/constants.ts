import type { ExamType, FileStatus } from "./types";

export const EXAM_TYPE_LABEL: Record<ExamType, string> = {
  labs: "تحاليل",
  radiology: "أشعة",
};

export const EXAM_TYPE_OPTIONS = (Object.keys(EXAM_TYPE_LABEL) as ExamType[]).map((value) => ({
  value,
  label: EXAM_TYPE_LABEL[value],
}));

export const FILE_STATUS_LABEL: Record<FileStatus, string> = {
  accepted: "مقبولة",
  pending: "معلقة",
  rejected: "مرفوضة",
  expired: "منتهية الصلاحية",
};
