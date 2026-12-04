"use client";

import type { StatusFilter } from "@/features/access/types";
import { cn } from "@/lib/cn";

const TABS: Array<{ id: StatusFilter; label: string }> = [
  { id: "all", label: "الكل" },
  { id: "active", label: "نشطة" },
  { id: "pending", label: "معلقة" },
  { id: "expired", label: "منتهية" },
  { id: "rejected", label: "لم تُقبل" },
];

type Props = {
  value: StatusFilter;
  counts: Record<StatusFilter, number>;
  onChange: (v: StatusFilter) => void;
};

export function StatusTabs({ value, counts, onChange }: Props) {
  return (
    <div
      role="tablist"
      aria-label="حالة الطلب"
      className="sj-no-scrollbar flex w-full min-w-0 items-stretch gap-2 overflow-x-auto border-b border-border-disabled sm:gap-8"
    >
      {TABS.map((tab) => {
        const selected = value === tab.id;
        return (
          <button
            key={tab.id}
            role="tab"
            type="button"
            aria-selected={selected}
            onClick={() => onChange(tab.id)}
            className={cn(
              "-mb-px inline-flex min-h-11 shrink-0 cursor-pointer items-center justify-center gap-2 whitespace-nowrap border-b-2 px-2 pb-2.5 pt-2 text-sm transition-colors sm:min-h-12 sm:gap-2 sm:px-0 sm:py-3 sm:text-base",
              selected
                ? "border-brand-blue border-b-[3px] font-semibold text-brand-blue"
                : "border-transparent font-normal text-secondary hover:text-ink",
            )}
          >
            <span>{tab.label}</span>
            <span
              aria-label={`${counts[tab.id]} طلب`}
              className="inline-flex h-[21px] w-[38px] min-w-[38px] shrink-0 items-center justify-center gap-[10px] rounded-[4px] bg-[#F0F5F9] p-1 px-2 text-center font-sans text-base font-normal leading-[26px] text-[#2B6CB0] [font-variant-numeric:tabular-nums]"
            >
              {counts[tab.id]}
            </span>
          </button>
        );
      })}
    </div>
  );
}
