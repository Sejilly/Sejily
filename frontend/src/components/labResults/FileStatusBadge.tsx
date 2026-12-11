import type { FileStatus } from "@/features/labResults/types";
import { FILE_STATUS_LABEL } from "@/features/labResults/constants";
import { cn } from "@/lib/cn";

const STYLE: Record<FileStatus, string> = {
  accepted: "bg-[#D1FAE5] text-[#047857]",
  pending: "bg-[#FEF3C7] text-[#D97706]",
  rejected: "bg-[#FEE2E2] text-[#B91C1C]",
  expired: "bg-[#F1F5F9] text-[#475569]",
};

export function FileStatusBadge({ status, className }: { status: FileStatus; className?: string }) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-md px-2 py-0.5 text-xs leading-5 font-normal whitespace-nowrap",
        STYLE[status],
        className,
      )}
    >
      {FILE_STATUS_LABEL[status]}
    </span>
  );
}
