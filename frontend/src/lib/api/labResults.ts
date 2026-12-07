import type {
  ExamType,
  FileStatus,
  LabFile,
  LabSubmission,
  LabSubmissionDetails,
} from "@/features/labResults/types";
import { apiFetch, apiFetchBlob } from "./client";

// Doctor-side exam history. Contract: Sejily_CenterExams_Frontend_Integration_Contract.docx
const BASE = "/api/center-exams";

// The backend route is currently "Details{id}" (no slash). When it's changed to "Details/{id}", add the slash here.
const detailsPath = (submissionId: string) => `${BASE}/Details${encodeURIComponent(submissionId)}`;

type HistoryItemDto = {
  submissionId: number;
  patientName: string;
  maskedNationalId: string;
  workplaceId: number;
  workplaceName: string;
  reportType: string;
  submittedAt: string;
};

type FileDto = {
  fileId: number;
  examName: string;
  originalFileName: string;
  procedureDate: string;
  bodyPart: string | null;
  /** Pending | Verified | Rejected | Expired (| Draft, internal) */
  verificationStatus: string;
};

type DetailsDto = {
  submissionId: number;
  patient: { name: string; maskedNationalId: string };
  workplace: { workplaceId: number; name: string };
  reportType: string;
  submittedAt: string;
  files: FileDto[];
};

const toExamType = (reportType: string): ExamType => (/radiolog/i.test(reportType) ? "radiology" : "labs");

function toFileStatus(status: string): FileStatus {
  switch (status?.toLowerCase()) {
    case "verified":
      return "accepted";
    case "rejected":
      return "rejected";
    case "expired":
      return "expired";
    default:
      return "pending";
  }
}

function toFile(f: FileDto): LabFile {
  return {
    id: String(f.fileId),
    name: f.originalFileName,
    testType: f.examName,
    performedAt: f.procedureDate,
    status: toFileStatus(f.verificationStatus),
    bodyPart: f.bodyPart?.trim() || undefined,
  };
}

function toSubmission(d: HistoryItemDto): LabSubmission {
  return {
    id: String(d.submissionId),
    patientName: d.patientName,
    nationalId: d.maskedNationalId,
    workplaceId: String(d.workplaceId),
    workplace: d.workplaceName,
    sentAt: d.submittedAt,
    examType: toExamType(d.reportType),
  };
}

/** GET /api/center-exams/MyExamSubmissions: the doctor's submitted operations, newest first. */
export async function listSubmissions(signal?: AbortSignal): Promise<LabSubmission[]> {
  const items = await apiFetch<HistoryItemDto[] | null>(`${BASE}/MyExamSubmissions`, { signal });
  return (Array.isArray(items) ? items : [])
    .map(toSubmission)
    .sort((a, b) => Date.parse(b.sentAt) - Date.parse(a.sentAt));
}

/** GET /api/center-exams/Details{id}: one submission with its files and their verification status. */
export async function getSubmissionDetails(submissionId: string, signal?: AbortSignal): Promise<LabSubmissionDetails> {
  const d = await apiFetch<DetailsDto>(detailsPath(submissionId), { signal });
  return {
    id: String(d.submissionId),
    patientName: d.patient.name,
    nationalId: d.patient.maskedNationalId,
    workplaceId: String(d.workplace.workplaceId),
    workplace: d.workplace.name,
    sentAt: d.submittedAt,
    examType: toExamType(d.reportType),
    files: (d.files ?? []).map(toFile),
  };
}

/**
 * GET /api/center-exams/{submissionId}/files/{fileId}: the PDF itself.
 * Protected by the Bearer token, so it must be fetched here (not opened as a plain link).
 */
export async function fetchLabFile(submissionId: string, fileId: string, signal?: AbortSignal): Promise<Blob> {
  const blob = await apiFetchBlob(`${BASE}/${encodeURIComponent(submissionId)}/files/${encodeURIComponent(fileId)}`, {
    signal,
  });
  return blob.type === "application/pdf" ? blob : new Blob([blob], { type: "application/pdf" });
}
