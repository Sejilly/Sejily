import { ROUTES } from "@/lib/routes";

export const ENFORCE_ROLE_GUARD = false;

export const SPECIALTY_KEY = "sejily_specialty";

export type DoctorKind = "general" | "examCenter";

export function isExamCenterSpecialty(value: unknown): boolean {
  if (typeof value !== "string") return false;
  const v = value.trim().toLowerCase();
  return (
    v.includes("أشعة") || v.includes("اشعة") || v.includes("تحاليل") ||
    v.includes("radiolog") || v.includes("analysis") || v.includes("lab")
  );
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

export function extractSpecialty(data: unknown, token?: string): string | null {
  const keys = ["specialization", "specialty", "Specialization", "Specialty"];
  const pick = (o: Record<string, unknown> | null | undefined) => {
    if (!o) return null;
    for (const k of keys) if (typeof o[k] === "string" && o[k]) return o[k] as string;
    return null;
  };
  const direct = pick(data as Record<string, unknown> | null);
  if (direct) return direct;
  const doctor = (data as { doctor?: Record<string, unknown> } | null)?.doctor;
  return pick(doctor) ?? pick(token ? decodeJwt(token) : null);
}

export function saveSpecialty(specialty: string | null) {
  try {
    if (specialty) sessionStorage.setItem(SPECIALTY_KEY, specialty);
    else sessionStorage.removeItem(SPECIALTY_KEY);
  } catch {}
}

export function getDoctorKind(): DoctorKind {
  if (typeof window === "undefined") return "general";
  try {
    const s = sessionStorage.getItem(SPECIALTY_KEY) ?? process.env.NEXT_PUBLIC_DEV_SPECIALTY;
    return isExamCenterSpecialty(s) ? "examCenter" : "general";
  } catch {
    return "general";
  }
}

export function getDoctorExamType(): "Analysis" | "Radiology" | null {
  if (typeof window === "undefined") return null;
  try {
    const s = (sessionStorage.getItem(SPECIALTY_KEY) ?? process.env.NEXT_PUBLIC_DEV_SPECIALTY ?? "").toLowerCase();
    if (!s) return null;
    if (s.includes("أشعة") || s.includes("اشعة") || s.includes("radiolog")) return "Radiology";
    if (s.includes("تحاليل") || s.includes("analysis") || s.includes("lab")) return "Analysis";
    return null;
  } catch {
    return null;
  }
}

export const homeRouteFor = (kind: DoctorKind) =>
  kind === "examCenter" ? ROUTES.labResults : ROUTES.dashboard;
