export type ExamType = "labs" | "radiology";
export type FileStatus = "accepted" | "pending" | "rejected"| "expired";

export type LabFile = {
  id: string;
  /** Display name, e.g. "صورة دم كاملة أحمد عبدالله.pdf" */
  name: string;
  /** Short test code shown as a chip, e.g. "CBC" */
  testType: string;
  /** ISO date the test was performed */
  performedAt: string;
  /** Patient verification status of this file */
  status: FileStatus;
  /** Radiology only */
  bodyPart?: string;
};

/** One row of the history table. */
export type LabSubmission = {
  id: string;
  patientName: string;
  /** Already masked by the backend, e.g. "**********1042" */
  nationalId: string;
  workplaceId: string;
  workplace: string;
  sentAt: string;
  examType: ExamType;
};

/** What the "عرض الملفات" popup loads (GET Details). */
export type LabSubmissionDetails = LabSubmission & { files: LabFile[] };

export type LabFilters = { query: string; sort: string; workplace: string;};
