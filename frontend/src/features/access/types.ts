export type AccessStatus = "active" | "pending" | "expired" | "rejected";
export type AccessType = "normal" | "emergency";
export type StatusFilter = "all" | AccessStatus;

export type AccessRequest = {
  id: string;
  patientName: string;
  nationalId: string;
  workplaceId: string;
  workplace: string;
  requestedAt: string;
  endsAt: string | null;
  status: AccessStatus;
  type: AccessType;
  validity: string | null;
  canClose: boolean;
  extendedByPatient?: boolean;
  endReason?: "closed" | "expired" | null;
};

export type Workplace = { id: string; name: string; supportsEmergencyAccess: boolean; workplaceType?: string };

export type Doctor = { name: string; specialty: string };

export type PatientLookup = {
  patientId: number;
  nationalId: string;
  maskedName: string;
  doctorName: string;
  specialization: string;
  requestedAt: string;
};

export type CreateRequestInput = {
  workplaceId: string;
  type: AccessType;
  patientId: number;
  emergencyAck: boolean;
};

export type LookupFailure =
  | "not_found"
  | "self"
  | "invalid"
  | "emergency_not_allowed"
  | "forbidden"
  | "declaration_required"
  | "server";

export type LookupPatientResult =
  | { ok: true; patient: PatientLookup }
  | { ok: false; reason: LookupFailure };

export type CreateRequestResult =
  | { ok: true; request: AccessRequest | null }
  | { ok: false; reason: "duplicate" | "active_access" | "active_emergency" | LookupFailure };

export type EndAccessResult =
  | { ok: true; request: AccessRequest | null }
  | { ok: false; reason: "not_active" | "not_found" | "server" };
