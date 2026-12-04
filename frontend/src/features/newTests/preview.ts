import type { LookupPatientResult, Workplace } from "@/features/access/types";
import type { CreateLabSubmissionResponse } from "@/lib/api/labResults";

export const NEW_TESTS_PREVIEW = true;

export const PREVIEW_PATIENT = { maskedName: "منى ع*** ا*****", nationalId: "00000000001042" };
export const PREVIEW_WORKPLACE = "مركز الحياة للتحاليل";
export const PREVIEW_FILES = [
  { id: 1, fileName: "صورة دم كاملة أحمد عبدالله.pdf", examName: "صورة دم CBC", procedureDate: "2026-10-20", bodyPart: "", examType: "Analysis" as const },
  { id: 2, fileName: "تحليل دهون أحمد عبدالله.pdf", examName: "Lipid", procedureDate: "2026-10-20", bodyPart: "", examType: "Analysis" as const },
];

export const PREVIEW_WORKPLACES: Workplace[] = [
  { id: "1", name: "مركز الحياة للتحاليل", supportsEmergencyAccess: false, workplaceType: "MedicalLab" },
  { id: "2", name: "مركز النور للأشعة", supportsEmergencyAccess: false, workplaceType: "RadiologyCenter" },
];

const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));

export async function mockLookupPatient(nationalId: string): Promise<LookupPatientResult> {
  await wait(400);
  if (nationalId === "00000000000000") return { ok: false, reason: "not_found" };
  if (nationalId === "11111111111111") return { ok: false, reason: "self" };
  return {
    ok: true,
    patient: {
      patientId: 1,
      nationalId,
      maskedName: PREVIEW_PATIENT.maskedName,
      doctorName: "",
      specialization: "",
      requestedAt: new Date().toISOString(),
    },
  };
}

/** رفع وهمي بتقدم تدريجي. أي ملف اسمه فيه "fail" أو "فشل" بيفشل عشان تجرب حالة الفشل وإعادة المحاولة. */
export async function mockUploadFile(file: File, onProgress: (bytes: number) => void): Promise<{ uploadId: string }> {
  const steps = 6;
  for (let i = 1; i <= steps; i++) {
    await wait(220);
    if (i === 4 && /fail|فشل/i.test(file.name)) throw new Error("upload failed");
    onProgress(Math.round((file.size * i) / steps));
  }
  return { uploadId: `mock-${Date.now()}` };
}

export async function mockCreateSubmission(): Promise<CreateLabSubmissionResponse> {
  await wait(500);
  const now = new Date();
  return { submissionId: "MOCK-1", status: "Pending", sentAt: now.toISOString(), expiresAt: new Date(now.getTime() + 48 * 3600_000).toISOString() };
}
