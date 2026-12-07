import { ROUTES } from "@/lib/routes";

export const ENFORCE_ROLE_GUARD = true;

export const SPECIALTY_KEY = "sejily_specialty";

export type DoctorKind = "general" | "examCenter";

export function isRadiologySpecialty(value: unknown): boolean {
  return typeof value === "string" && /radiolog|x-?ray|أشعة|اشعة|الأشعة|الاشعة|اشعه/i.test(value);
}

export function isLabSpecialty(value: unknown): boolean {
  return typeof value === "string" && /lab|analy|patholog|تحاليل|تحليل|تحاليل/i.test(value);
}

export function isExamCenterSpecialty(value: unknown): boolean {
  return isRadiologySpecialty(value) || isLabSpecialty(value);
}

function decodeJwt(token: string): Record<string, unknown> | null {
  try {
    const part = token.split(".")[1];
    if (!part) return null;
    const b64 = part.replace(/-/g, "+").replace(/_/g, "/");
    const json = decodeURIComponent(
      atob(b64).split("").map((c) => "%" + c.charCodeAt(0).toString(16).padStart(2, "0")).join("")
    );
    return JSON.parse(json);
  } catch {
    return null;
  }
}

export const EXAM_CENTER_KEY = "sejily_exam_center";

function flatten(v: unknown, out: Array<[string, string]> = [], key = ""): Array<[string, string]> {
  if (typeof v === "string") out.push([key, v]);
  else if (Array.isArray(v)) v.forEach((x) => flatten(x, out, key));
  else if (v && typeof v === "object") for (const [k, x] of Object.entries(v)) flatten(x, out, k);
  return out;
}

export function extractSpecialty(data: unknown, token?: string): string | null {
  const sources = [data, token ? decodeJwt(token) : null];
  for (const src of sources) {
    const pairs = flatten(src);
    const named = pairs.find(([k, v]) => /special/i.test(k) && v.trim());
    if (named) return named[1];
  }
  return null;
}

export function saveSpecialty(specialty: string | null) {
  try {
    if (specialty) sessionStorage.setItem(SPECIALTY_KEY, specialty);
    else sessionStorage.removeItem(SPECIALTY_KEY);
  } catch {}
}

export function saveExamCenterFlag(on: boolean) {
  try {
    if (on) sessionStorage.setItem(EXAM_CENTER_KEY, "1");
    else sessionStorage.removeItem(EXAM_CENTER_KEY);
  } catch {}
}

export function getDoctorKind(): DoctorKind {
  if (typeof window === "undefined") return "general";
  try {
    const s = sessionStorage.getItem(SPECIALTY_KEY) ?? process.env.NEXT_PUBLIC_DEV_SPECIALTY;
    if (isExamCenterSpecialty(s) || sessionStorage.getItem(EXAM_CENTER_KEY) === "1") return "examCenter";
    return "general";
  } catch {
    return "general";
  }
}

export function getDoctorExamType(): "Analysis" | "Radiology" | null {
  if (typeof window === "undefined") return null;
  try {
    const s = sessionStorage.getItem(SPECIALTY_KEY) ?? process.env.NEXT_PUBLIC_DEV_SPECIALTY ?? "";
    if (isRadiologySpecialty(s)) return "Radiology";
    if (isLabSpecialty(s)) return "Analysis";
    return null;
  } catch {
    return null;
  }
}

export const homeRouteFor = (kind: DoctorKind) =>
  kind === "examCenter" ? ROUTES.labResults : ROUTES.dashboard;
