"use client";

import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent } from "react";
import { cn } from "@/lib/cn";
import { TriangleDownIcon } from "@/components/icons";
import { shellClass } from "./TextInput";

export type ComboOption = { label: string; group?: string; meta?: string };

type Props = {
  id: string;
  value: string;
  onChange: (text: string) => void;
  /** يتنادى لما المستخدم يختار اقتراح من القائمة. */
  onSelect?: (option: ComboOption) => void;
  options: ComboOption[];
  /** normalizer للمقارنة (عربي/إنجليزي). */
  normalize?: (s: string) => string;
  placeholder?: string;
  invalid?: boolean;
  disabled?: boolean;
  /** نص صف "استخدام ..." لما اللي مكتوب مش في القائمة. */
  customLabel?: (text: string) => string;
  maxLength?: number;
};

const defaultNormalize = (s: string) => s.trim().toLowerCase();

/** فيلد نص حر + قائمة اقتراحات بتتفلتر مع الكتابة. اللي مش في القائمة يتقبل عادي. */
export function ComboBox({
  id, value, onChange, onSelect, options, normalize = defaultNormalize,
  placeholder, invalid, disabled, customLabel = (t) => `استخدام «${t}»`, maxLength = 120,
}: Props) {
  const listId = useId();
  const rootRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(-1);

  const q = normalize(value);
  const filtered = useMemo(
    () => (q ? options.filter((o) => normalize(o.label).includes(q)) : options),
    [options, q, normalize],
  );
  const hasExact = useMemo(() => !!q && options.some((o) => normalize(o.label) === q), [options, q, normalize]);
  const showCustom = !!value.trim() && !hasExact;
  // ترتيب العرض: الاقتراحات ثم صف "استخدام ..." (index = filtered.length)
  const total = filtered.length + (showCustom ? 1 : 0);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: PointerEvent) => {
      if (!rootRef.current?.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener("pointerdown", onDown);
    return () => document.removeEventListener("pointerdown", onDown);
  }, [open]);

  useEffect(() => {
    if (active < 0) return;
    document.getElementById(`${listId}-${active}`)?.scrollIntoView({ block: "nearest" });
  }, [active, listId]);

  const choose = (index: number) => {
    if (index < filtered.length) {
      const o = filtered[index];
      onChange(o.label);
      onSelect?.(o);
    } // صف "استخدام ..." معناه نفضل على النص المكتوب زي ما هو
    setOpen(false);
    setActive(-1);
  };

  const onKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      if (!open) { setOpen(true); return; }
      if (!total) return;
      const step = e.key === "ArrowDown" ? 1 : -1;
      setActive((a) => (a + step + total) % total);
    } else if (e.key === "Enter") {
      if (open && active >= 0) { e.preventDefault(); choose(active); }
      else if (open) setOpen(false);
    } else if (e.key === "Escape" || e.key === "Tab") {
      setOpen(false);
    }
  };

  // أسماء الجروبات بتظهر مرة قبل أول عنصر فيها
  let lastGroup: string | undefined;

  return (
    <div ref={rootRef} className="relative">
      <div className={shellClass(invalid, disabled)}>
        <input
          ref={inputRef}
          id={id}
          type="text"
          role="combobox"
          aria-expanded={open}
          aria-controls={listId}
          aria-autocomplete="list"
          aria-activedescendant={open && active >= 0 ? `${listId}-${active}` : undefined}
          aria-invalid={invalid || undefined}
          aria-describedby={invalid ? `${id}-error` : undefined}
          autoComplete="off"
          disabled={disabled}
          maxLength={maxLength}
          value={value}
          placeholder={placeholder}
          onFocus={() => setOpen(true)}
          onChange={(e) => { onChange(e.target.value); setOpen(true); setActive(-1); }}
          onKeyDown={onKeyDown}
          className="h-full min-w-0 flex-1 bg-transparent px-4 py-3 text-sm text-ink outline-none placeholder:text-disabled disabled:text-disabled"
        />
        <button
          type="button"
          tabIndex={-1}
          aria-label="عرض الاقتراحات"
          disabled={disabled}
          onMouseDown={(e) => e.preventDefault()}
          onClick={() => { setOpen((o) => !o); inputRef.current?.focus(); }}
          className="flex h-6 items-center border-s border-line px-3 text-muted"
        >
          <TriangleDownIcon />
        </button>
      </div>

      {open && total > 0 && (
        <ul
          id={listId}
          role="listbox"
          className="absolute inset-x-0 top-full z-30 mt-1 max-h-64 overflow-y-auto rounded-lg border border-line bg-white py-1 shadow-lg"
        >
          {filtered.map((o, i) => {
            const header = o.group && o.group !== lastGroup ? o.group : null;
            lastGroup = o.group;
            return (
              <li key={`${o.group ?? ""}-${o.label}`} role="presentation">
                {header && <p className="px-4 pb-1 pt-2 text-xs font-semibold text-muted">{header}</p>}
                <div
                  id={`${listId}-${i}`}
                  role="option"
                  aria-selected={o.label === value}
                  onMouseDown={(e) => e.preventDefault()}
                  onMouseEnter={() => setActive(i)}
                  onClick={() => choose(i)}
                  className={cn(
                    "cursor-pointer px-4 py-2 text-sm text-ink",
                    active === i && "bg-[#F1F5F9]",
                    o.label === value && "font-semibold",
                  )}
                >
                  {o.label}
                </div>
              </li>
            );
          })}
          {showCustom && (
            <li role="presentation" className={cn(filtered.length > 0 && "mt-1 border-t border-line pt-1")}>
              <div
                id={`${listId}-${filtered.length}`}
                role="option"
                aria-selected={false}
                onMouseDown={(e) => e.preventDefault()}
                onMouseEnter={() => setActive(filtered.length)}
                onClick={() => choose(filtered.length)}
                className={cn("cursor-pointer px-4 py-2 text-sm text-brand-blue", active === filtered.length && "bg-[#F1F5F9]")}
              >
                {customLabel(value.trim())}
              </div>
            </li>
          )}
        </ul>
      )}
    </div>
  );
}
