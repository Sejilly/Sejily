import type { LabSubmission } from "@/features/labResults/types";
import { formatTableDate } from "@/features/access/format";
import { cn } from "@/lib/cn";

const COLUMNS: Array<{ label: string; className?: string }> = [
  { label: "اسم المريض" },
  { label: "الرقم القومي" },
  { label: "جهة العمل", className: "hidden lg:table-cell" },
  { label: "تاريخ الإرسال" },
  { label: "إجراءات", className: "!text-center" },
];

type Props = {
  rows: LabSubmission[];
  loading: boolean;
  onView: (s: LabSubmission) => void;
  /** Row to emphasise (opened from a notification). */
  highlightId?: string | null;
};

const EMPTY_TEXT = "لا توجد فحوصات مطابقة.";

function Empty() {
  return (
    <div className="rounded-xl border border-border-disabled px-5 py-14 text-center text-sm text-secondary">
      {EMPTY_TEXT}
    </div>
  );
}

function CardList({ rows, loading, onView, highlightId }: Props) {
  if (loading) {
    return (
      <ul className="space-y-3" aria-hidden>
        {Array.from({ length: 4 }).map((_, i) => (
          <li key={i} className="space-y-3 rounded-xl border border-border-disabled p-4">
            <div className="h-4 w-1/2 animate-pulse rounded bg-border-disabled" />
            <div className="h-3 w-3/4 animate-pulse rounded bg-border-disabled" />
            <div className="h-3 w-2/3 animate-pulse rounded bg-border-disabled" />
          </li>
        ))}
      </ul>
    );
  }
  if (rows.length === 0) return <Empty />;

  return (
    <ul className="space-y-3">
      {rows.map((s) => (
        <li
          key={s.id}
          data-submission-id={s.id}
          className={cn(
            "space-y-3 rounded-xl border p-4 transition-colors duration-500",
            s.id === highlightId ? "border-brand-blue bg-[#E3EEF9]" : "border-border-disabled bg-white",
          )}
        >
          <p className="text-sm font-semibold text-ink">{s.patientName}</p>

          <dl className="grid grid-cols-2 gap-x-4 gap-y-2.5 text-xs">
            <div>
              <dt className="text-secondary">الرقم القومي</dt>
              <dd className="mt-0.5 text-ink">
                <span dir="ltr" className="inline-block tabular-nums">{s.nationalId}</span>
              </dd>
            </div>
            <div className="col-span-2">
              <dt className="text-secondary">جهة العمل</dt>
              <dd className="mt-0.5 text-ink">{s.workplace}</dd>
            </div>
            <div className="col-span-2">
              <dt className="text-secondary">تاريخ الإرسال</dt>
              <dd className="mt-0.5 text-ink">{formatTableDate(s.sentAt)}</dd>
            </div>
          </dl>

          <button
            type="button"
            onClick={() => onView(s)}
            aria-label={`عرض ملفات ${s.patientName}`}
            className="h-11 w-full cursor-pointer rounded-lg border border-line bg-white text-sm font-medium text-ink hover:bg-surface focus-visible:outline-2 focus-visible:outline-brand-blue"
          >
            عرض الملفات
          </button>
        </li>
      ))}
    </ul>
  );
}

function DataTable({ rows, loading, onView, highlightId }: Props) {
  return (
    <div className="overflow-x-auto rounded-xl border border-border-disabled">
      <table className="w-full border-collapse text-xs text-ink">
        <thead>
          <tr className="bg-[#F0F5F9] text-secondary">
            {COLUMNS.map((c) => (
              <th
                key={c.label}
                scope="col"
                className={cn(
                  "px-4 py-3.5 text-start text-sm font-semibold text-secondary lg:px-5",
                  c.className
                )}
              >
                {c.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {loading &&
            Array.from({ length: 6 }).map((_, i) => (
              <tr key={i} className={i % 2 ? "bg-surface" : "bg-white"}>
                {COLUMNS.map((c) => (
                  <td key={c.label} className={cn("px-4 py-4 lg:px-5", c.className)}>
                    <div className="h-3 w-3/4 animate-pulse rounded bg-border-disabled" />
                  </td>
                ))}
              </tr>
            ))}

          {!loading && rows.length === 0 && (
            <tr>
              <td colSpan={COLUMNS.length} className="px-5 py-14 text-center text-sm text-secondary">
                {EMPTY_TEXT}
              </td>
            </tr>
          )}

          {!loading &&
            rows.map((s, i) => (
              <tr
                key={s.id}
                data-submission-id={s.id}
                className={cn(
                  "text-sm font-normal text-ink transition-colors duration-500",
                  s.id === highlightId ? "bg-[#E3EEF9]" : i % 2 ? "bg-surface" : "bg-white",
                )}
              >
                <td className="px-4 py-3.5 lg:px-5">{s.patientName}</td>
                <td className="px-4 py-3.5 lg:px-5">
                  <span dir="ltr" className="inline-block tabular-nums">{s.nationalId}</span>
                </td>
                <td className="hidden px-4 py-3.5 lg:table-cell lg:px-5">{s.workplace}</td>
                <td className="px-4 py-3.5 whitespace-nowrap lg:px-5">{formatTableDate(s.sentAt)}</td>
                <td className="px-4 py-3.5 lg:px-5 text-center">
                  <button
                    type="button"
                    onClick={() => onView(s)}
                    aria-label={`عرض ملفات ${s.patientName}`}
                    className="h-7 cursor-pointer rounded-md border border-line bg-surface px-3 text-sm whitespace-nowrap text-ink hover:bg-white focus-visible:outline-2 focus-visible:outline-brand-blue"
                  >
                    عرض الملفات
                  </button>
                </td>
              </tr>
            ))}
        </tbody>
      </table>
    </div>
  );
}

export function LabResultsTable(props: Props) {
  return (
    <>
      <div className="md:hidden"><CardList {...props} /></div>
      <div className="hidden md:block"><DataTable {...props} /></div>
    </>
  );
}
