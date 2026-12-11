import { parseUtc } from "@/features/access/format";

const pad = (n: number) => String(n).padStart(2, "0");

/** 20/10/2026 */
export function formatShortDate(iso: string) {
  // Values without a timezone (e.g. procedureDate "2026-12-06T00:00:00") are calendar dates:
  // read them as written so the user's timezone can never shift the day.
  if (!/(Z|[+-]\d{2}:?\d{2})$/.test(iso)) {
    const m = iso.match(/^(\d{4})-(\d{2})-(\d{2})/);
    if (m) return `${m[3]}/${m[2]}/${m[1]}`;
  }
  const d = parseUtc(iso);
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()}`;
}
