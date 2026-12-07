import type { LookupPatientResult, Workplace } from "@/features/access/types";
import type { CenterExamDraft, ConfirmExamResponse } from "@/lib/api/centerExams";

export const NEW_TESTS_PREVIEW = process.env.NEXT_PUBLIC_NEW_TESTS_PREVIEW === "true";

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

export async function mockCreateDraft(files: Array<{ examName: string; procedureDate: string; bodyPart?: string; file: File }>): Promise<CenterExamDraft> {
  await wait(500);
  return {
    submissionId: 1,
    status: "Draft",
    patient: { maskedName: PREVIEW_PATIENT.maskedName, maskedNationalId: "**********1042" },
    files: files.map((f, i) => ({
      fileId: i + 1,
      examName: f.examName,
      procedureDate: f.procedureDate,
      originalFileName: f.file.name,
      bodyPart: f.bodyPart ?? null,
    })),
  };
}

export async function mockConfirm(): Promise<ConfirmExamResponse> {
  await wait(500);
  return { message: "Exam submission was submitted successfully.", submissionId: 1, status: "Submitted", submittedAt: new Date().toISOString(), closedAccesses: 1 };
}
