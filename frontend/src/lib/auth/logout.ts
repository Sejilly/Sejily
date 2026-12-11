import { clearToken } from "@/lib/api/client";
import { saveExamCenterFlag, saveSpecialty } from "@/lib/auth/role";
import {
  clearLocalPushToken,
  removePushDeviceFromBackend,
} from "@/lib/push/webPush";

export async function logoutSession(): Promise<void> {
  try {
    await removePushDeviceFromBackend();
  } finally {
    clearToken();
    saveSpecialty(null);
    saveExamCenterFlag(false);
    void clearLocalPushToken();
  }
}
