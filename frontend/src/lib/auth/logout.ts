import { clearToken } from "@/lib/api/client";
import { saveSpecialty } from "@/lib/auth/role";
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
    void clearLocalPushToken();
  }
}
