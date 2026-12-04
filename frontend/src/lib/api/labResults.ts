import type { LabSubmission } from "@/features/labResults/types";
import { MOCK_SUBMISSIONS } from "@/features/labResults/mock";
import { apiFetch } from "./client";

/**
 * Lab-results history for the signed-in doctor, newest first.
 *
 * TODO: the backend endpoint isn't available yet, so this returns sample data.
 * When it is, replace the body with something like:
 *
 *   const res = await apiFetch<LabSubmissionsDto>("/api/lab-results/doctor-submissions", { signal });
 *   return res.items.map(toLabSubmission).sort((a, b) => b.sentAt.localeCompare(a.sentAt));
 *
 * (map DTO -> LabSubmission in a `toLabSubmission` function, as `toAccessRequest` does in access.ts).
 * The UI components don't need to change.
 */
export async function listSubmissions(signal?: AbortSignal): Promise<LabSubmission[]> {
  await new Promise((r) => setTimeout(r, 250));
  if (signal?.aborted) throw new DOMException("Aborted", "AbortError");
  return [...MOCK_SUBMISSIONS].sort((a, b) => b.sentAt.localeCompare(a.sentAt));
}

const UPLOAD_PATH = process.env.NEXT_PUBLIC_LAB_TEST_UPLOAD_PATH ?? "/api/lab-results/uploads";
const SUBMISSIONS_PATH = process.env.NEXT_PUBLIC_LAB_TEST_SUBMISSIONS_PATH ?? "/api/lab-results/submissions";

export type UploadedLabFile = {
  uploadId: string;
};

export type LabExamSubmissionFile = {
  uploadId: string;
  examName: string;
  examType: "Analysis" | "Radiology";
  procedureDate: string;
  bodyPart?: string;
  originalFileName: string;
};

export type CreateLabSubmissionInput = {
  patientId: number;
  nationalId: string;
  workplaceId: number;
  files: LabExamSubmissionFile[];
};

export type CreateLabSubmissionResponse = {
  submissionId?: string | number;
  status?: string;
  sentAt?: string;
  expiresAt?: string;
  message?: string;
};

type UploadResponse = {
  uploadId?: string | number;
  fileId?: string | number;
  id?: string | number;
  file?: { id?: string | number; uploadId?: string | number };
};

export async function uploadLabTestFile(file: File): Promise<UploadedLabFile> {
  const data = new FormData();
  data.append("file", file, file.name);
  const response = await apiFetch<UploadResponse>(UPLOAD_PATH, {
    method: "POST",
    body: data,
  });
  const uploadId = response?.uploadId ?? response?.fileId ?? response?.id ?? response?.file?.uploadId ?? response?.file?.id;
  if (uploadId === undefined || uploadId === null || uploadId === "") {
    throw new Error("لم يُرجع الخادم معرّف الملف المرفوع.");
  }
  return { uploadId: String(uploadId) };
}

export async function createLabSubmission(input: CreateLabSubmissionInput): Promise<CreateLabSubmissionResponse> {
  const response = await apiFetch<CreateLabSubmissionResponse | null>(SUBMISSIONS_PATH, {
    method: "POST",
    body: input,
  });
  return response ?? { status: "Pending" };
}
