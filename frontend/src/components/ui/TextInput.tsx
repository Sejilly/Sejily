"use client";

import {
  forwardRef,
  useRef,
  type InputHTMLAttributes,
  type ReactNode,
} from "react";
import DatePicker from "react-datepicker";
import { BsExclamationCircleFill } from "react-icons/bs";
import type { Locale } from "date-fns";
import { cn } from "@/lib/cn";

type DatePickerOptions = {
  selected: Date | null;
  onChange: (date: Date | null) => void;
  locale?: Locale;
  dateFormat?: string;
  placeholderText?: string;
  calendarStartDay?: 0 | 1 | 2 | 3 | 4 | 5 | 6;
  maxDate?: Date;
};

type Props = InputHTMLAttributes<HTMLInputElement> & {
  endAdornment?: ReactNode;
  invalid?: boolean;
  numeric?: boolean;
  datePicker?: DatePickerOptions;
  adornmentPosition?: "start" | "end";
  success?: boolean;
};

export const shellClass = (
  invalid?: boolean,
  disabled?: boolean,
  success?: boolean,
  hasDatePicker?: boolean,
) =>
  cn(
    "relative flex h-12.5 w-full min-w-0 items-center rounded-lg border bg-white transition-colors",
    !hasDatePicker && "overflow-hidden",
    "focus-within:border-brand-blue focus-within:ring-2 focus-within:ring-brand-blue/20",
    success
      ? "border-emerald-600 border ring-emerald-600/20"
      : invalid
        ? "border-danger shadow-[0_0_6px_rgba(185,28,28,0.25)]"
        : "border-line",
    disabled && "bg-surface",
  );
export const TextInput = forwardRef<HTMLInputElement, Props>(
  function TextInput(
    {
      endAdornment,
      invalid,
      success,
      numeric,
      datePicker,
      adornmentPosition = "start",
      className,
      ...rest
    },
    ref,
  ) {
    const datePickerRef = useRef<DatePicker>(null);

    const inputClass = cn(
      "h-full min-w-0 flex-1 bg-transparent px-3 py-3 text-base text-ink outline-none sm:px-4 sm:text-sm",
      "placeholder:text-disabled disabled:text-disabled read-only:text-disabled",
      numeric && "text-right",
      className,
    );

    const containerClass = cn(
      shellClass(
  invalid,
  rest.disabled || rest.readOnly,
  success,
  Boolean(datePicker),
),
      adornmentPosition === "end" && "flex-row-reverse",
    );

    return (
      <div className={containerClass}>
        {datePicker ? (
          <>
            {endAdornment && (
              <button
                type="button"
                aria-label="فتح التقويم"
                disabled={rest.disabled || rest.readOnly}
                onClick={() => datePickerRef.current?.setOpen(true)}
                className="flex h-6 shrink-0 items-center border-e border-line px-3 text-disabled disabled:cursor-not-allowed"
              >
                {endAdornment}
              </button>
            )}

            <DatePicker
              showMonthDropdown
              showYearDropdown
              dropdownMode="select"
              yearDropdownItemNumber={100}
              scrollableYearDropdown
              ref={datePickerRef}
              selectsRange={false}
              id={rest.id}
              name={rest.name}
              selected={datePicker.selected}
              onChange={datePicker.onChange}
              dateFormat={datePicker.dateFormat ?? "dd/MM/yyyy"}
              locale={datePicker.locale}
              placeholderText={
                datePicker.placeholderText ?? rest.placeholder
              }
              calendarStartDay={datePicker.calendarStartDay}
              maxDate={datePicker.maxDate}
              disabled={rest.disabled}
              readOnly={rest.readOnly}
              required={rest.required}
              aria-invalid={invalid ? "true" : undefined}
              aria-describedby={
                invalid && rest.id
                  ? `${rest.id}-error`
                  : undefined
              }
              wrapperClassName="h-full min-w-0 flex-1"
              className={cn(inputClass, "w-full")}
              calendarClassName="!font-sans"
              popperPlacement="bottom-end"
              popperClassName="register-datepicker-popper"
            />
          </>
        ) : (
          <>
            {endAdornment && (
              <div className={ cn("flex h-6 shrink-0 items-center border-line px-3 text-disabled",
                adornmentPosition === "start" && "border-e border-line"

              )}>
                {endAdornment}
              </div>
            )}

            <input
              ref={ref}
              dir={numeric ? "ltr" : undefined}
              inputMode={numeric ? "numeric" : undefined}
              aria-invalid={invalid || undefined}
              aria-describedby={
                invalid && rest.id
                  ? `${rest.id}-error`
                  : undefined
              }
              className={inputClass}
              {...rest}
            />
            {invalid && (
              <BsExclamationCircleFill
                aria-hidden
                size={24}
                className="me-4 shrink-0 text-be-error"
              />
            )}
          </>
        )}
      </div>
    );
  },
);

TextInput.displayName = "TextInput";