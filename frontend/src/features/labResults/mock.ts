import type { ExamType, FileStatus, LabFile, LabSubmission } from "./types";

// Built from local date parts so the UI shows exactly these values in any timezone.
const at = (y: number, m: number, d: number, h = 0, min = 0) => new Date(y, m - 1, d, h, min).toISOString();

const file = (id: string, name: string, testType: string, performedAt: string, status: FileStatus): LabFile => ({
  id,
  name,
  testType,
  performedAt,
  status,
});

const LIFE = { workplaceId: "1", workplace: "مركز الحياة للتحاليل" };
const HOPE = { workplaceId: "2", workplace: "مركز الرجاء للأشعة" };
const NILE = { workplaceId: "3", workplace: "مستشفى النيل العام" };

const sub = (
  id: string,
  patientName: string,
  last4: string,
  place: typeof LIFE,
  sentAt: string,
  examType: ExamType,
  files: LabFile[],
): LabSubmission => ({ id, patientName, nationalId: `**********${last4}`, ...place, sentAt, examType, files });

/**
 * Sample data used until the lab-results endpoint is connected.
 * See `lib/api/labResults.ts`.
 */
export const MOCK_SUBMISSIONS: LabSubmission[] = [
  sub("1", "منى ع*** إ***", "1042", LIFE, at(2026, 10, 21, 15, 20), "labs", [
    file("1-1", "صورة دم كاملة أحمد عبدالله.pdf", "CBC", at(2026, 10, 20), "accepted"),
    file("1-2", "صورة دم كاملة أحمد عبدالله.pdf", "Lipid Panel", at(2026, 10, 20), "pending"),
  ]),
  sub("2", "خالد م*** ح***", "8831", HOPE, at(2026, 10, 18, 11, 30), "radiology", [
    file("2-1", "أشعة على الصدر.pdf", "X-Ray", at(2026, 10, 17), "accepted"),
  ]),
  sub("3", "رحاب ع*** م***", "4519", NILE, at(2026, 10, 8, 13, 15), "both", [
    file("3-1", "رنين مغناطيسي على الركبة.pdf", "MRI", at(2026, 10, 7), "accepted"),
    file("3-2", "تحليل سكر تراكمي.pdf", "HbA1c", at(2026, 10, 7), "pending"),
  ]),
  sub("4", "عمرو ح*** ك***", "6703", NILE, at(2026, 10, 10, 16, 50), "labs", [
    file("4-1", "وظائف كلى.pdf", "Kidney Panel", at(2026, 10, 9), "rejected"),
  ]),
  sub("5", "سارة أ*** م***", "9124", HOPE, at(2026, 10, 18, 11, 30), "radiology", [
    file("5-1", "أشعة مقطعية على البطن.pdf", "CT", at(2026, 10, 17), "pending"),
  ]),
  sub("6", "محمود ط*** ع***", "3351", HOPE, at(2026, 10, 22, 10, 45), "radiology", [
    file("6-1", "أشعة على العمود الفقري.pdf", "X-Ray", at(2026, 10, 21), "accepted"),
  ]),
  sub("7", "فاطمة ه*** س***", "7782", LIFE, at(2026, 10, 10, 16, 50), "labs", [
    file("7-1", "وظائف كبد.pdf", "LFT", at(2026, 10, 9), "accepted"),
  ]),
  sub("8", "إبراهيم ع*** ق***", "5094", LIFE, at(2026, 10, 8, 13, 15), "labs", [
    file("8-1", "تحليل غدة درقية.pdf", "TSH", at(2026, 10, 7), "accepted"),
  ]),
  sub("9", "نور م*** ف***", "6215", LIFE, at(2026, 10, 22, 10, 45), "labs", [
    file("9-1", "صورة دم كاملة.pdf", "CBC", at(2026, 10, 21), "pending"),
  ]),
  sub("10", "أحمد م*** ع***", "2589", LIFE, at(2026, 10, 22, 10, 45), "labs", [
    file("10-1", "تحليل فيتامين د.pdf", "Vitamin D", at(2026, 10, 21), "accepted"),
  ]),
];
