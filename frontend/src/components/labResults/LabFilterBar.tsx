"use client";

import { LuSearch } from "react-icons/lu";
import { FilterMenu } from "@/components/access/FilterBar";
import { EXAM_TYPE_OPTIONS } from "@/features/labResults/constants";
import type { LabFilters } from "@/features/labResults/types";

type Props = {
  filters: LabFilters;
  workplaces: string[];
  onChange: (patch: Partial<LabFilters>) => void;
};

export function LabFilterBar({ filters, workplaces, onChange }: Props) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <label className="relative block w-full sm:w-72">
        <span className="sr-only">بحث باسم المريض</span>
        <LuSearch className="pointer-events-none absolute inset-s-3 top-1/2 size-4.5 -translate-y-1/2 text-disabled" />
        <input
          type="search"
          value={filters.query}
          onChange={(e) => onChange({ query: e.target.value })}
          placeholder="ابحث بإسم المريض..."
          className="h-10 w-full rounded-lg border border-line bg-white ps-10 pe-3 text-sm font-normal text-ink outline-none placeholder:text-disabled focus:border-brand-blue focus:ring-2 focus:ring-brand-blue/20"
        />
      </label>

      <div className="flex divide-x divide-line rounded-lg border border-line bg-white">
        <FilterMenu
          label="تاريخ الإرسال"
          value={filters.sort}
          onChange={(sort) => onChange({ sort })}
          options={[
            { value: "newest", label: "الأحدث أولاً" },
            { value: "oldest", label: "الأقدم أولاً" },
          ]}
        />
        <FilterMenu
          label="جهة العمل"
          value={filters.workplace}
          onChange={(workplace) => onChange({ workplace })}
          options={workplaces.map((w) => ({ value: w, label: w }))}
        />
        <FilterMenu
          label="نوع الفحص"
          value={filters.examType}
          onChange={(examType) => onChange({ examType })}
          options={EXAM_TYPE_OPTIONS}
        />
      </div>
    </div>
  );
}
