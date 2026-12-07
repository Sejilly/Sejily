export type ExamType = "labs" | "radiology" | "both";
export type FileStatus = "accepted" | "pending" | "rejected";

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
  /** Where to open the file; when missing the name is not a link */
  url?: string;
};

export type LabSubmission = {
  id: string;
  patientName: string;
  /** Already masked by the backend, e.g. "**********1042" */
  nationalId: string;
  workplaceId: string;
  workplace: string;
  sentAt: string;
  examType: ExamType;
  files: LabFile[];
};

export type LabFilters = { query: string; sort: string; workplace: string; examType: string };
