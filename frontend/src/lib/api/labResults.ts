import { apiFetch } from "./client";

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
