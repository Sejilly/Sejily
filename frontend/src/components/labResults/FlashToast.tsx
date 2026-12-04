"use client";

import { useEffect, useState } from "react";
import { Toast } from "@/components/access/Toast";

export const FLASH_KEY = "sejily_flash";

export function FlashToast() {
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    try {
      const m = sessionStorage.getItem(FLASH_KEY);
      if (m) {
        sessionStorage.removeItem(FLASH_KEY);
        setMessage(m);
      }
    } catch {}
  }, []);

  return message ? <Toast message={message} tone="success" onDone={() => setMessage(null)} /> : null;
}
