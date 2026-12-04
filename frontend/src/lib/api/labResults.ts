import type { LabSubmission } from "@/features/labResults/types";
import { MOCK_SUBMISSIONS } from "@/features/labResults/mock";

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
