"use client";

import { useEffect } from "react";
import { LuCircleAlert, LuCircleCheck, LuInfo } from "react-icons/lu";

export type ToastData = { message: string; tone: "success" | "error" | "info" };

const ICON = {
  success: <LuCircleCheck className="size-5 text-emerald-400" />,
  error: <LuCircleAlert className="size-5 text-red-400" />,
  info: <LuInfo className="size-5 text-sky-300" />,
};

export function Toast({ message, tone, onDone }: ToastData & { onDone: () => void }) {
  useEffect(() => {
    const t = setTimeout(onDone, 3500);
    return () => clearTimeout(t);
  }, [message, onDone]);

  return (
    <div role={tone === "error" ? "alert" : "status"} aria-live="polite" className="fixed inset-x-0 bottom-6 z-60 flex justify-center px-4">
      <div className="sj-pop-in flex items-center gap-2 rounded-xl bg-ink px-4 py-3 text-sm text-white shadow-lg">
        {ICON[tone]}
        {message}
      </div>
    </div>
  );
}
