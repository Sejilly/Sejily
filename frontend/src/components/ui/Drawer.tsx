"use client";

import { useEffect, useRef, type ReactNode } from "react";
import { CloseIcon } from "@/components/icons";

type Props = {
  open: boolean;
  onClose: () => void;
  title: string;
  badge?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  overlay?: ReactNode;
  locked?: boolean;
};

export function Drawer({ open, onClose, title, badge, children, footer, overlay, locked }: Props) {
  const ref = useRef<HTMLElement>(null);

  const latest = useRef({ onClose, locked });
  useEffect(() => {
    latest.current = { onClose, locked };
  });

  useEffect(() => {
    if (!open) return;
    const prev = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    ref.current?.focus();
    return () => {
      document.body.style.overflow = prev;
    };
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape" && !latest.current.locked) latest.current.onClose();
    };
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, [open]);

  if (!open) return null;

  return (
    <div dir="ltr" className="fixed inset-0 z-50 flex items-center justify-end">
      <div
        className="sj-fade-in absolute inset-0 bg-ink/40"
        onClick={() => !locked && onClose()}
        aria-hidden
      />

      <aside
        ref={ref}
        role="dialog"
        aria-modal="true"
        aria-labelledby="drawer-title"
        tabIndex={-1}
        dir="rtl"
        className="sj-drawer-in relative z-10 flex h-dvh w-full flex-col gap-8 overflow-hidden bg-white px-5 py-6 shadow-[0_0_200px_rgba(0,0,0,0.45)] outline-none sm:max-w-[486px] sm:gap-16 sm:px-8 sm:py-16"
      >
        <div className="flex min-h-0 w-full flex-1 flex-col gap-8 overflow-y-auto overscroll-contain">
          <header className="flex w-full shrink-0 items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-4">
              <h2 id="drawer-title" className="whitespace-nowrap text-xl font-semibold leading-7 text-black">
                {title}
              </h2>
              {badge}
            </div>

            <button
              type="button"
              onClick={onClose}
              disabled={locked}
              aria-label="إغلاق"
              className="grid size-6 shrink-0 cursor-pointer place-items-center rounded-md text-secondary hover:bg-surface disabled:cursor-not-allowed disabled:opacity-50"
            >
              <CloseIcon className="size-6" />
            </button>
          </header>

          <div className="w-full shrink-0">{children}</div>
        </div>

        {footer && (
          <footer className="flex w-full shrink-0 flex-col gap-4">
            {footer}
          </footer>
        )}

        {overlay}
      </aside>
    </div>
  );
}
