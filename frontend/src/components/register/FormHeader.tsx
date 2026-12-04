import type { ReactNode } from "react";

export function FormHeader({
  title,
  hint,
  description,
  action,
}: {
  title: string;
  /** Muted text beside the title,for example "( 1 جهة عمل مُضافة )" */
  hint?: string;
  description: string;
  /** Button shown at the inline-end (left in RTL) */
  action?: ReactNode;
}) {
  return (
    <div className="mb-5 flex min-w-0 flex-col items-start gap-2 sm:mb-7 sm:flex-row sm:justify-between sm:gap-4 lg:mb-8">
      <div className="w-full min-w-0 sm:flex-1">
        <h2 className="break-words text-lg font-semibold leading-7 text-ink sm:text-xl">
          {title}
          {hint && <span className="ms-2  text-sm font-normal text-disabled">{hint}</span>}
        </h2>
        <p className="mt-1.5 max-w-2xl break-words text-xs leading-6 font-normal text-ink sm:mt-2 sm:text-sm">{description}</p>
      </div>
      {action}
    </div>
  );
}