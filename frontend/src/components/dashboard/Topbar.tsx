"use client";

import { LuMenu } from "react-icons/lu";
import { NotificationsMenu } from "@/components/notifications/NotificationsMenu";

export function Topbar({ title, onMenu }: { title: string; onMenu: () => void }) {
  return (
    <header className="flex h-14 shrink-0 items-center justify-between border-b border-border-disabled/60 bg-surface px-4 sm:px-6">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onMenu}
          aria-label="فتح القائمة"
          className="grid size-9 cursor-pointer place-items-center rounded-lg text-secondary hover:bg-white lg:hidden"
        >
          <LuMenu className="size-5" />
        </button>
        <span className="text-base font-normal text-ink">{title}</span>
      </div>

      <div className="flex items-center gap-3">
        <NotificationsMenu />
        <button
          type="button"
          aria-label="الحساب"
          className="group flex h-8 cursor-pointer items-center gap-2 rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-blue"
        >
          <span className="grid size-8 place-items-center rounded-full border border-border-disabled transition-colors group-hover:bg-white">
            <svg width="24" height="24" viewBox="0 0 16 16" fill="#334155" aria-hidden="true">
              <path d="M8 8a3 3 0 1 0 0-6 3 3 0 0 0 0 6m2-3a2 2 0 1 1-4 0 2 2 0 0 1 4 0m4 8c0 1-1 1-1 1H3s-1 0-1-1 1-4 6-4 6 3 6 4m-1-.004c-.001-.246-.154-.986-.832-1.664C11.516 10.68 10.289 10 8 10s-3.516.68-4.168 1.332c-.678.678-.83 1.418-.832 1.664z" />
            </svg>
          </span>
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
            <path d="M3.5 5.75L8 10.25L12.5 5.75" stroke="#94A3B8" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </button>
      </div>
    </header>
  );
}
