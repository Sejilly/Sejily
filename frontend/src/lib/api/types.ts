
export interface WorkPlacePayload {
  type: string;
  name: string;
  address: string;
  licenseNumber: string;
}

export interface RegisterDoctorRequest {
  nationalID: string;
  fullName: string;
  address: string;
  dateOfBirth: string;
  phoneNumber: string;
  password: string;
  confirmPassword: string;
  syndicateCardNumber: string;
  medicalLicenseNumber: string;
  specialization: string;
  workPlaces: WorkPlacePayload[];
}

export interface RegisterDoctorResponse {
  message: string;
  userId: number;
  doctor: {
    syndicateCardNumber: string;
    medicalLicenseNumber: string;
    specialization: string;
    isVerified: boolean;
  };
  workplaces: unknown[];
}

export type DoctorRequestStatus = "Pending" | "Active" | "Expired" | "NotAccepted";

export interface MyWorkplaceDto {
  workplaceId: number;
  name: string;
  workplaceType: string;
  isPrimary: boolean;
}

export interface PreviewRequestDto {
  doctorName: string;
  specialization: string;
  workplaceId: number;
  workplaceName: string;
  accessType: "Normal" | "Emergency";
  patientId: number;
  maskedPatientName: string;
  requestDateTime: string;
}

export interface SendNormalResponse {
  message: string;
  requestId: number;
  status: string;
  accessType: "Normal";
  sentAt: string;
  expiresAt: string;
}

export interface SendEmergencyResponse {
  message: string;
  requestId: number;
  accessId: number;
  status: string;
  accessType: "Emergency";
  validityType: string;
  startAt: string;
  expiresAt: string;
  patientResponse: string | null;
}

export interface DoctorMyRequestItemDto {
  requestId: number;
  patientId: number;
  patientName: string;
  maskedNationalId: string;
  workplaceId: number;
  workplaceName: string;
  sentAt: string;
  accessType: "Normal" | "Emergency";
  isEmergency: boolean;
  status: DoctorRequestStatus;
  statusLabel: string;
  patientResponse: string | null;
}

export interface DoctorMyRequestsDto {
  statusCounts: { all: number; active: number; pending: number; expired: number; notAccepted: number };
  totalCount: number;
  requests: DoctorMyRequestItemDto[];
}

export interface DoctorRequestDetailsDto {
  requestId: number;
  accessType: "Normal" | "Emergency";
  status: DoctorRequestStatus;
  statusLabel: string;
  sentAt: string;
  decision: string | null;
  decidedAt: string | null;
  doctor: { doctorId: number; name: string; specialization: string };
  patient: { patientId: number; name: string; nationalId: string };
  workplace: { workplaceId: number; name: string; type: string; address: string };
  access: {
    accessId: number;
    validityType: string;
    startAt: string;
    expiresAt: string | null;
    closedAt: string | null;
    isClosed: boolean;
    isExpired: boolean;
  } | null;
  emergencyReview: {
    doctorDeclaredAt: string;
    declarationVersion: string;
    declarationText: string;
    patientResponse: string | null;
    respondedAt: string | null;
    escalatedAt: string | null;
  } | null;
}

export interface CloseAccessResponse {
  message: string;
  requestId: number;
}

export interface NotificationDto {
  id: number;
  type: string;
  title: string;
  body: string;
  isRead: boolean;
  createdAt: string;
  requestId: number | null;
  /** Lab-results submission id; only sent for lab notifications */
  submissionId?: number | null;
  /** Lab-results file id; only sent for lab notifications */
  examFileId?: number | null;
  subjectPatientId: number | null;
}

export interface NotificationsPageDto {
  items: NotificationDto[];
  nextCursor: string | null;
}
