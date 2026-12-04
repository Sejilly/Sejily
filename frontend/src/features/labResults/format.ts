import { parseUtc } from "@/features/access/format";

const pad = (n: number) => String(n).padStart(2, "0");

/** 20/10/2026 */
export function formatShortDate(iso: string) {
  const d = parseUtc(iso);
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()}`;
}
