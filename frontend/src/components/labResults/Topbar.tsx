"use client";

import Link from "next/link";
import { LuMenu } from "react-icons/lu";
import { NotificationsMenu } from "@/components/notifications/NotificationsMenu";

export type Crumb = { label: string; href?: string };

type TopbarProps = {
  title: string;
  crumbs?: Crumb[];
  onMenu: () => void;
};

export function Topbar({ title, crumbs, onMenu }: TopbarProps) {
  const hasCrumbs = Boolean(crumbs?.length);
  const parentCrumb = hasCrumbs ? crumbs![crumbs!.length - 2] : undefined;
  const currentCrumb = hasCrumbs ? crumbs![crumbs!.length - 1] : undefined;

  return (
    <header className="flex h-16 shrink-0 items-center justify-between border-b border-border-disabled/60 bg-surface px-4 sm:px-6">
      <div className="flex items-center gap-3">
    <header className="flex h-16 w-full min-w-0 shrink-0 items-center justify-between gap-1 border-b border-border-disabled/60 bg-[#F2F5F9] px-2 sm:gap-2 sm:px-5 lg:px-6">
      <div className="flex min-w-0 flex-1 items-center gap-1 sm:gap-3">
        <button
          type="button"
          onClick={onMenu}
          aria-label="فتح القائمة"
          className="grid size-9 shrink-0 cursor-pointer place-items-center rounded-lg text-secondary transition-colors hover:bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-blue lg:hidden"
        >
          <LuMenu className="size-5" />
        </button>
        {crumbs?.length ? (
          <nav aria-label="مسار التنقل" className="flex items-center gap-3 text-base leading-6.5 font-normal text-ink">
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

        {hasCrumbs && currentCrumb ? (
          <>
            <div className="flex min-w-0 flex-1 flex-col justify-center gap-0 sm:hidden">
              {parentCrumb && (
                <Link
                  href={parentCrumb.href ?? "/lab-results"}
                  className="block max-w-full truncate text-[11px] font-normal leading-[15px] text-secondary transition-opacity hover:opacity-70"
                >
                  {parentCrumb.label}
                </Link>
              )}
              <span
                aria-current="page"
                className="block max-w-full truncate whitespace-nowrap text-[13px] font-semibold leading-[18px] text-ink"
              >
                {currentCrumb.label}
              </span>
            </div>

            <nav
              aria-label="مسار التنقل"
              className="hidden min-w-0 flex-1 items-center gap-2 overflow-hidden whitespace-nowrap text-sm font-normal leading-6 text-ink sm:flex sm:gap-3 sm:text-base"
            >
              {crumbs!.map((crumb, index) => {
                const last = index === crumbs!.length - 1;
                return (
                  <span
                    key={`${crumb.label}-${index}`}
                    className={[
                      "inline-flex min-w-0 items-center gap-2 sm:gap-3",
                      !last ? "shrink-0" : "min-w-0 flex-1",
                    ].join(" ")}
                  >
                    {index > 0 && (
                      <span aria-hidden className="shrink-0 text-[#97A2B6]">
                        /
                      </span>
                    )}
                    {crumb.href && !last ? (
                      <Link href={crumb.href} className="shrink-0 text-ink transition-opacity hover:opacity-70">
                        {crumb.label}
                      </Link>
                    ) : (
                      <span
                        aria-current={last ? "page" : undefined}
                        className="block min-w-0 overflow-hidden text-ellipsis whitespace-nowrap text-ink"
                      >
                        {crumb.label}
                      </span>
                    )}
                  </span>
                );
              })}
            </nav>
          </>
        ) : (
          <span className="min-w-0 flex-1 truncate whitespace-nowrap text-sm font-normal leading-6 text-ink sm:text-base">
            {title}
          </span>
        )}
      </div>

      <div className="flex shrink-0 items-center gap-1.5 sm:gap-3">
        <NotificationsMenu />
        <button
          type="button"
          aria-label="الحساب"
          className="group flex h-9 shrink-0 cursor-pointer items-center gap-1 rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-blue sm:gap-2"
        >
          <span className="grid size-8 place-items-center rounded-full border border-border-disabled transition-colors group-hover:bg-white">
            <svg width="24" height="24" viewBox="0 0 16 16" fill="#334155" aria-hidden="true">
              <path d="M8 8a3 3 0 1 0 0-6 3 3 0 0 0 0 6m2-3a2 2 0 1 1-4 0 2 2 0 0 1 4 0m4 8c0 1-1 1-1 1H3s-1 0-1-1 1-4 6-4 6 3 6 4m-1-.004c-.001-.246-.154-.986-.832-1.664C11.516 10.68 10.289 10 8 10s-3.516.68-4.168 1.332c-.678.678-.83 1.418-.832 1.664z" />
            </svg>
          </span>
          <svg className="hidden size-3.5 shrink-0 min-[360px]:block sm:size-4" viewBox="0 0 16 16" fill="none" aria-hidden="true">
            <path d="M3.5 5.75L8 10.25L12.5 5.75" stroke="#94A3B8" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </button>
      </div>
    </header>
  );
}
