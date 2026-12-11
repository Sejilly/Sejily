"use client";

import { useEffect, useRef, type ReactNode } from "react";
import { LuIdCard, LuUser } from "react-icons/lu";
import { Modal } from "@/components/ui/Modal";
import { NidIcon, ProfileIcon, WorkplaceIcon,PdfIcon } from "@/components/icons";
import { formatShortDate } from "@/features/labResults/format";
import type { LabFile, LabSubmission } from "@/features/labResults/types";
import { FileStatusBadge } from "./FileStatusBadge";


function InfoItem({ icon, label, children }: { icon: ReactNode; label: string; children: ReactNode }) {
  return (
    <div className="flex min-w-0 flex-1 items-center gap-3">
      <span className="grid size-10 shrink-0 place-items-center rounded-full bg-[#DCE8F3] text-brand-blue">{icon}</span>
      <div className="min-w-0">
        <dt className="text-sm leading-5 text-secondary">{label}</dt>
        <dd className="text-sm leading-6 font-normal text-ink wrap-break-word">{children}</dd>
      </div>
    </div>
  );
}

function FileRow({
  file,
  opening,
  highlighted,
  onOpen,
}: {
  file: LabFile;
  opening: boolean;
  highlighted: boolean;
  onOpen: (f: LabFile) => void;
}) {
  const ref = useRef<HTMLLIElement>(null);
  useEffect(() => {
    if (highlighted) ref.current?.scrollIntoView({ block: "nearest", behavior: "smooth" });
  }, [highlighted]);

  const nameClass =
    "cursor-pointer text-start text-sm font-semibold text-ink underline underline-offset-4 wrap-break-word focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-blue disabled:cursor-wait disabled:opacity-60";

  return (
    <li
      ref={ref}
      className={
        highlighted
          ? "flex flex-wrap items-center gap-x-4 gap-y-3 rounded-xl border border-brand-blue bg-[#F4F8FC] px-4 py-3 ring-2 ring-brand-blue/20"
          : "flex flex-wrap items-center gap-x-4 gap-y-3 rounded-xl border border-border-disabled bg-white px-4 py-3"
      }
    >
      <PdfIcon className="size-10 shrink-0" />

      <div className="min-w-0 flex-1 basis-48 space-y-1">
        <button type="button" onClick={() => onOpen(file)} disabled={opening} aria-busy={opening} className={nameClass}>
          {file.name}
        </button>
        <p className="text-xs leading-5 text-secondary">
          {opening ? "جارٍ فتح الملف..." : `تاريخ إجراء الفحص . ${formatShortDate(file.performedAt)}`}
        </p>
      </div>

      <div className="flex items-center gap-2">
        <span dir="ltr" className="rounded-md bg-surface px-2.5 py-1 text-xs leading-5 whitespace-nowrap text-secondary">
          {file.testType}
        </span>
        <FileStatusBadge status={file.status} />
      </div>
    </li>
  );
}

function FilesSkeleton() {
  return (
    <ul className="flex flex-col gap-3" aria-hidden>
      {[0, 1].map((i) => (
        <li key={i} className="flex items-center gap-4 rounded-xl border border-border-disabled bg-white px-4 py-3">
          <div className="size-10 shrink-0 animate-pulse rounded-lg bg-border-disabled" />
          <div className="flex-1 space-y-2">
            <div className="h-3.5 w-2/3 animate-pulse rounded bg-border-disabled" />
            <div className="h-3 w-1/3 animate-pulse rounded bg-border-disabled" />
          </div>
        </li>
      ))}
    </ul>
  );
}

type Props = {
  /** The history row that was clicked; shown immediately. */
  submission: LabSubmission | null;
  /** Files of the submission; null while they are loading or failed to load. */
  files: LabFile[] | null;
  error?: string;
  onRetry: () => void;
  /** Id of the file currently being downloaded, if any. */
  openingFileId: string | null;
  /** File to emphasise (opened from a notification). */
  highlightFileId?: string | null;
  onClose: () => void;
  onOpenFile: (f: LabFile) => void;
};

export function SubmissionDetailsModal({
  submission,
  files,
  error,
  onRetry,
  openingFileId,
  highlightFileId,
  onClose,
  onOpenFile,
}: Props) {
  const s = submission;
  return (
    <Modal
      open={Boolean(s)}
      onClose={onClose}
      title="تفاصيل عملية الإرسال"
      description="استعراض الملفات المرسلة وحالة تحقق المريض من كل ملف"
      className="sm:max-w-170!"
    >
      {s && (
        <div className="flex flex-col gap-8">
          <dl className="flex flex-col gap-4 rounded-xl bg-[#F0F5F9] p-4 sm:flex-row sm:items-center sm:gap-0">
            <InfoItem icon={<ProfileIcon/>} label="اسم المريض">
              {s.patientName}
            </InfoItem>
            <span aria-hidden className="mx-4 hidden h-10 w-px shrink-0 bg-line/70 sm:block" />
            <InfoItem icon={<NidIcon />} label="الرقم القومي">
              <span dir="ltr" className="inline-block tabular-nums">{s.nationalId}</span>
            </InfoItem>
            <span aria-hidden className="mx-4 hidden h-10 w-px shrink-0 bg-line/70 sm:block" />
            <InfoItem icon={<WorkplaceIcon className="size-5" />} label="جهة عملي">
              {s.workplace}
            </InfoItem>
          </dl>

          <section aria-labelledby="sent-files-title" className="space-y-3">
            <h3 id="sent-files-title" className="text-base font-semibold text-ink">الملفات المرسلة</h3>
            {error ? (
              <div role="alert" className="rounded-xl border border-border-disabled px-4 py-8 text-center text-sm text-secondary">
                <p>{error}</p>
                <button type="button" onClick={onRetry} className="mt-2 cursor-pointer font-semibold text-brand-blue">
                  إعادة المحاولة
                </button>
              </div>
            ) : !files ? (
              <FilesSkeleton />
            ) : files.length === 0 ? (
              <p className="rounded-xl border border-border-disabled px-4 py-8 text-center text-sm text-secondary">
                لا توجد ملفات في هذه العملية.
              </p>
            ) : (
              <ul className="flex flex-col gap-3">
                {files.map((f) => (
                  <FileRow
                    key={f.id}
                    file={f}
                    opening={openingFileId === f.id}
                    highlighted={highlightFileId === f.id}
                    onOpen={onOpenFile}
                  />
                ))}
              </ul>
            )}
          </section>
        </div>
      )}
    </Modal>
  );
}
