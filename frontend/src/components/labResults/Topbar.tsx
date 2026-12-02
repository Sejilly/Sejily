"use client";

import Link from "next/link";
import { LuMenu } from "react-icons/lu";
import { NotificationsMenu } from "@/components/notifications/NotificationsMenu";

export type Crumb = { label: string; href?: string };

export function Topbar({ title, crumbs, onMenu }: { title: string; crumbs?: Crumb[]; onMenu: () => void }) {
  return (
    <header className="flex h-16 shrink-0 items-center justify-between border-b border-border-disabled/60 bg-[#F2F5F9] px-4 sm:px-6">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onMenu}
          aria-label="فتح القائمة"
          className="grid size-9 cursor-pointer place-items-center rounded-lg text-secondary hover:bg-white lg:hidden"
        >
          <LuMenu className="size-5" />
        </button>
        {crumbs?.length ? (
          <nav aria-label="مسار التنقل" className="flex items-center gap-3 text-base leading-[26px] font-normal text-ink">
            {crumbs.map((c, i) => {
              const last = i === crumbs.length - 1;
              return (
                <span key={c.label} className="flex items-center gap-3">
                  {i > 0 && <span aria-hidden className="text-[#97A2B6]">/</span>}
                  {c.href && !last ? (
                    <Link href={c.href} className="text-ink transition-opacity hover:opacity-70">
                      {c.label}
                    </Link>
                  ) : (
                    <span aria-current={last ? "page" : undefined} className="text-ink">
                      {c.label}
                    </span>
                  )}
                </span>
              );
            })}
          </nav>
        ) : (
          <span className="text-base leading-[26px] font-normal text-ink">{title}</span>
        )}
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