import { apiFetch } from "./client";

const BASE = "/api/center-exams";

export type CenterExamFileInput = {
  file: File;
  examName: string;
  /** ISO date (yyyy-MM-dd), never in the future. */
  procedureDate: string;
  /** Radiology only; must be omitted/empty for laboratory files. */
  bodyPart?: string;
};

export type CreateExamDraftInput = {
  nationalId: string;
  workplaceId: number;
  files: CenterExamFileInput[];
};

export type CenterExamDraft = {
  submissionId: number;
  status: string;
  patient: { maskedName: string; maskedNationalId: string };
  files: Array<{
    fileId: number;
    examName: string;
    procedureDate: string;
    originalFileName: string;
    bodyPart: string | null;
  }>;
};

export type ConfirmExamResponse = {
  message: string;
  submissionId: number;
  status: string;
  submittedAt: string;
  closedAccesses: number;
};

/** POST /api/center-exams — multipart. Creates a Draft; nothing is visible to the patient until confirm. */
export function createExamDraft(input: CreateExamDraftInput): Promise<CenterExamDraft> {
  const form = new FormData();
  form.append("NationalId", input.nationalId);
  form.append("WorkplaceId", String(input.workplaceId));
  input.files.forEach((f, i) => {
    form.append(`Files[${i}].File`, f.file, f.file.name);
    form.append(`Files[${i}].ExamName`, f.examName);
    form.append(`Files[${i}].ProcedureDate`, f.procedureDate);
    if (f.bodyPart?.trim()) form.append(`Files[${i}].BodyPart`, f.bodyPart.trim());
  });
  // Don't set Content-Type: the browser adds the multipart boundary (client.ts skips it for FormData).
  return apiFetch<CenterExamDraft>(BASE, { method: "POST", body: form });
}

/** POST /api/center-exams/{id}/confirm — Draft -> Submitted, files become Pending. */
export function confirmExamSubmission(submissionId: number): Promise<ConfirmExamResponse> {
  return apiFetch<ConfirmExamResponse>(`${BASE}/${submissionId}/confirm`, { method: "POST" });
}

/** POST /api/center-exams/{id}/cancel — only valid while still a Draft; deletes the stored files. */
export function cancelExamDraft(submissionId: number): Promise<unknown> {
  return apiFetch(`${BASE}/${submissionId}/cancel`, { method: "POST" });
}

export type InitialData = {
  /** "Analysis" (lab) or "Radiology", derived from the doctor's specialty by the backend. */
  examType: "Analysis" | "Radiology" | null;
  workplaces: Array<{ id: string; name: string; type?: string }>;
};

const isObj = (v: unknown): v is Record<string, unknown> => !!v && typeof v === "object" && !Array.isArray(v);

function toExamType(v: unknown): InitialData["examType"] {
  if (typeof v !== "string") return null;
  if (/radiolog|أشعة|اشعة/i.test(v)) return "Radiology";
  if (/lab|analy|تحليل|تحاليل/i.test(v)) return "Analysis";
  return null;
}

/**
 * GET /api/center-exams/initial-data — the doctor's workplaces + whether they are a radiology or lab doctor.
 * The response shape isn't in the contract yet, so this parser is tolerant about key names.
 */
export function parseInitialData(raw: unknown): InitialData {
  const root = isObj(raw) ? raw : {};
  let examType: InitialData["examType"] = null;
  for (const [k, v] of Object.entries(root)) {
    if (/report|exam|special|type|kind/i.test(k) && !/workplace/i.test(k)) examType = examType ?? toExamType(v);
  }
  const list =
    (Array.isArray(raw) ? raw : null) ??
    (Object.entries(root).find(([k, v]) => /workplace/i.test(k) && Array.isArray(v))?.[1] as unknown[] | undefined) ??
    [];
  const workplaces = list.filter(isObj).map((w) => ({
    id: String(w.workplaceId ?? w.id ?? ""),
    name: String(w.name ?? w.workplaceName ?? ""),
    type: typeof (w.workplaceType ?? w.type) === "string" ? String(w.workplaceType ?? w.type) : undefined,
  })).filter((w) => w.id);
  if (!examType) examType = toExamType(root.reportType) ?? list.filter(isObj).map((w) => toExamType(w.reportType ?? w.examType)).find(Boolean) ?? null;
  return { examType, workplaces };
}

export async function getInitialData(): Promise<InitialData> {
  return parseInitialData(await apiFetch<unknown>(`${BASE}/initial-data`));
}
