import type {
  AccessRequest,
  AccessStatus,
  CreateRequestInput,
  CreateRequestResult,
  EndAccessResult,
  LookupFailure,
  LookupPatientResult,
  Workplace,
} from "@/features/access/types";
import { ApiError, apiFetch } from "./client";
import type {
  CloseAccessResponse,
  DoctorMyRequestItemDto,
  DoctorMyRequestsDto,
  DoctorRequestDetailsDto,
  DoctorRequestStatus,
  MyWorkplaceDto,
  PreviewRequestDto,
  SendEmergencyResponse,
  SendNormalResponse,
} from "./types";

const BASE = "/api/access-requests";
const CLOSE_BASE = "/api/access-requests/doctor";

const REQUEST_TTL_MS = 48 * 36e5;

const STATUS: Record<DoctorRequestStatus, AccessStatus> = {
  Pending: "pending",
  Active: "active",
  Expired: "expired",
  NotAccepted: "rejected",
};

const requestDeadline = (sentAt: string) => new Date(new Date(sentAt).getTime() + REQUEST_TTL_MS).toISOString();

export function toAccessRequest(d: DoctorMyRequestItemDto): AccessRequest {
  const status = STATUS[d.status] ?? "expired";
  return {
    id: String(d.requestId),
    patientName: d.patientName,
    nationalId: d.maskedNationalId,
    workplaceId: String(d.workplaceId),
    workplace: d.workplaceName,
    requestedAt: d.sentAt,
    endsAt: status === "pending" || status === "rejected" ? requestDeadline(d.sentAt) : null,
    status,
    type: d.accessType === "Emergency" ? "emergency" : "normal",
    validity: null,
    canClose: status === "active",
  };
}

export function detailsToAccessRequest(d: DoctorRequestDetailsDto): AccessRequest {
  const status = STATUS[d.status] ?? "expired";
  const a = d.access;
  let endsAt: string | null;
  if (status === "active") endsAt = a?.expiresAt ?? null;
  else if (status === "expired") endsAt = a?.closedAt ?? a?.expiresAt ?? null;
  else endsAt = requestDeadline(d.sentAt);

  return {
    id: String(d.requestId),
    patientName: d.patient.name,
    nationalId: d.patient.nationalId,
    workplaceId: String(d.workplace.workplaceId),
    workplace: d.workplace.name,
    requestedAt: d.sentAt,
    endsAt,
    status,
    type: d.accessType === "Emergency" ? "emergency" : "normal",
    validity: a?.validityType ?? null,
    canClose: status === "active" && !!a && !a.isClosed && !a.isExpired,
    endReason: status === "expired" ? (a?.isClosed ? "closed" : "expired") : null,
  };
}

export const toWorkplace = (w: MyWorkplaceDto): Workplace => ({
  id: String(w.workplaceId),
  name: w.name,
  supportsEmergencyAccess: w.workplaceType === "GovernmentHospital",
  workplaceType: w.workplaceType,
});

export async function listRequests(signal?: AbortSignal): Promise<AccessRequest[]> {
  const res = await apiFetch<DoctorMyRequestsDto>(`${BASE}/doctor-my-requests?status=All`, { signal });
  return res.requests.map(toAccessRequest).sort((a, b) => b.requestedAt.localeCompare(a.requestedAt));
}

export async function getRequest(id: string): Promise<AccessRequest> {
  return detailsToAccessRequest(await apiFetch<DoctorRequestDetailsDto>(`${BASE}/${encodeURIComponent(id)}`));
}

export async function endAccess(id: string): Promise<EndAccessResult> {
  try {
    await apiFetch<CloseAccessResponse>(`${CLOSE_BASE}/${encodeURIComponent(id)}/close`, {
      method: "POST",
      body: { confirmed: true },
    });
  } catch (e) {
    if (e instanceof ApiError) {
      if (e.status === 409) return { ok: false, reason: "not_active" };
      if (e.status === 404) return { ok: false, reason: "not_found" };
    }
    return { ok: false, reason: "server" };
  }
  try {
    return { ok: true, request: await getRequest(id) };
  } catch {
    return { ok: true, request: null };
  }
}

export async function listWorkplaces(): Promise<Workplace[]> {
  const rows = await apiFetch<MyWorkplaceDto[]>(`${BASE}/my-workplaces`);
  return rows.map(toWorkplace);
}

function failureOf(e: unknown): LookupFailure {
  if (!(e instanceof ApiError)) return "server";
  const text = e.raw.join(" ");
  if (e.status === 404) return /workplace/i.test(text) ? "server" : "not_found";
  if (e.status === 403) return "forbidden";
  if (e.status === 400) {
    if (/own (patient )?record/i.test(text)) return "self";
    if (/only from government/i.test(text)) return "emergency_not_allowed";
    if (/declaration/i.test(text)) return "declaration_required";
    return "invalid";
  }
  return "server";
}

export async function lookupPatient(
  nationalId: string,
  workplaceId: string,
  type: "normal" | "emergency",
): Promise<LookupPatientResult> {
  try {
    const r = await apiFetch<PreviewRequestDto>(`${BASE}/preview`, {
      method: "POST",
      body: {
        nationalId,
        workplaceId: Number(workplaceId),
        accessType: type === "emergency" ? "Emergency" : "Normal",
      },
    });
    return {
      ok: true,
      patient: {
        patientId: r.patientId,
        nationalId,
        maskedName: r.maskedPatientName,
        doctorName: r.doctorName,
        specialization: r.specialization,
        requestedAt: r.requestDateTime,
      },
    };
  } catch (e) {
    return { ok: false, reason: failureOf(e) };
  }
}

export async function createRequest(input: CreateRequestInput): Promise<CreateRequestResult> {
  const workplaceId = Number(input.workplaceId);
  let requestId: number;
  try {
    if (input.type === "emergency") {
      const r = await apiFetch<SendEmergencyResponse>(`${BASE}/emergency`, {
        method: "POST",
        body: { patientId: input.patientId, workplaceId, declarationAccepted: input.emergencyAck },
      });
      requestId = r.requestId;
    } else {
      const r = await apiFetch<SendNormalResponse>(`${BASE}/normal`, {
        method: "POST",
        body: { patientId: input.patientId, workplaceId },
      });
      requestId = r.requestId;
    }
  } catch (e) {
    if (e instanceof ApiError && e.status === 409) {
      const text = e.raw.join(" ");
      if (/active emergency/i.test(text)) return { ok: false, reason: "active_emergency" };
      if (/active access/i.test(text)) return { ok: false, reason: "active_access" };
      return { ok: false, reason: "duplicate" };
    }
    return { ok: false, reason: failureOf(e) };
  }

  try {
    return { ok: true, request: await getRequest(String(requestId)) };
  } catch {
    return { ok: true, request: null };
  }
}
