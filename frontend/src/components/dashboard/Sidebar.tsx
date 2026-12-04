"use client";

import { logoutSession } from "@/lib/auth/logout";
import Image from "next/image";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { LuChevronsRight } from "react-icons/lu";
import { useState, type ComponentType } from "react";
import { ROUTES } from "@/lib/routes";
import { cn } from "@/lib/cn";
import {
  DashboardIcon,
  AccessIcon,
  AssistantIcon,
  WorkplacesIcon,
  SettingsIcon,
  LogoutIcon,
} from "@/components/icons";

type Item = {
  label: string;
  href: string;
  icon: ComponentType<{ className?: string }>;
  match: (path: string) => boolean;
};

const trim = (p: string) => p.replace(/\/+$/, "") || "/";

const MAIN: Item[] = [
  { label: "لوحة التحكم", href: ROUTES.dashboard, icon: DashboardIcon, match: (p) => trim(p) === ROUTES.dashboard },
  { label: "إدارة الوصول", href: ROUTES.access, icon: AccessIcon, match: (p) => trim(p).startsWith(ROUTES.access) },
  { label: "المساعد الذكي", href: `${ROUTES.dashboard}/assistant`, icon: AssistantIcon, match: (p) => p.includes("/assistant") },
];

const GENERAL: Item[] = [
  { label: "جهات العمل", href: `${ROUTES.dashboard}/workplaces`, icon: WorkplacesIcon, match: (p) => p.includes("/workplaces") },
  { label: "الإعدادات", href: `${ROUTES.dashboard}/settings`, icon: SettingsIcon, match: (p) => p.includes("/settings") },
];

type Props = {
  collapsed: boolean;
  onToggle: () => void;
  mobile?: boolean;
  onNavigate?: () => void;
};

const focus = "outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
const itemBase = cn("flex h-[42px] cursor-pointer items-center gap-3 rounded-xl px-4 py-2 text-base font-normal leading-[26px] transition-colors", focus);
const itemSlim = "w-[42px] justify-center rounded-lg p-2";
const itemIdle = "text-secondary hover:bg-white/60";
const itemActive = "bg-sidebar-active text-ink";

export function Sidebar({ collapsed, onToggle, mobile, onNavigate }: Props) {
  const pathname = usePathname();
  const router = useRouter();
  const slim = collapsed && !mobile;
  const [loggingOut, setLoggingOut] = useState(false);

  const logout = async () => {
    if (loggingOut) return;
    setLoggingOut(true);

    try {
      await logoutSession();
    } finally {
      onNavigate?.();
      router.replace(ROUTES.login);
      router.refresh();
    }
  };

  const renderItem = (item: Item) => {
    const active = item.match(pathname);
    const Icon = item.icon;
    return (
      <li key={item.href} className={cn(slim && "flex justify-center")}>
        <Link
          href={item.href}
          onClick={onNavigate}
          aria-current={active ? "page" : undefined}
          aria-label={slim ? item.label : undefined}
          title={slim ? item.label : undefined}
          className={cn(itemBase, slim && itemSlim, active ? itemActive : itemIdle)}
        >
          <Icon className={cn("size-6 shrink-0", active ? "text-icon-active" : "text-icon")} />
          {!slim && <span className="truncate">{item.label}</span>}
        </Link>
      </li>
    );
  };

  const sectionLabel = (text: string) => (
    <p
      className={cn(
        "whitespace-nowrap text-sm font-semibold leading-5 text-disabled",
        slim ? "text-center" : "text-start",
      )}
    >
      {text}
    </p>
  );

  const logo = (
    <span className="relative block size-9 shrink-0 overflow-hidden">
      <Image
        src="/Sejily/logo-icon.svg"
        alt="شعار سجلّي"
        width={68}
        height={68}
        priority
        className="absolute top-1/2 left-1/2 size-[68px] max-w-none -translate-x-1/2 -translate-y-1/2"
      />
    </span>
  );

  return (
    <aside
      className={cn(
        "flex h-full min-h-0 flex-col gap-10 overflow-hidden px-4 pt-7 pb-10",
        "bg-[linear-gradient(173.78deg,#D9E5EF_0%,#EFF8F5_50%,#F0F5F9_100%)]",
        "transition-[width] duration-200 ease-out",
        mobile ? "w-[264px] max-w-[85vw]" : slim ? "w-[74px]" : "w-[264px]",
      )}
    >
      <div className={cn("flex h-9 shrink-0 items-center", slim ? "justify-center" : "justify-between")}>
        {slim ? (
          <button
            type="button"
            onClick={onToggle}
            aria-label="توسيع القائمة"
            aria-expanded={false}
            title="توسيع القائمة"
            className={cn("rounded-lg transition-transform hover:scale-110 cursor-pointer", focus)}
          >
            {logo}
          </button>
        ) : (
          <div className="flex min-w-0 items-center gap-4">
            {logo}
            <span className="whitespace-nowrap text-2xl font-bold leading-8 text-logo">سِجِلّي</span>
          </div>
        )}

        {!mobile && !slim && (
          <button
            type="button"
            onClick={onToggle}
            aria-label="طيّ القائمة"
            aria-expanded
            className={cn(
              "grid size-6 shrink-0 cursor-pointer place-items-center rounded bg-white text-icon transition-colors hover:bg-white/80",
              focus,
            )}
          >
            <LuChevronsRight className="size-4" />
          </button>
        )}
      </div>

      <nav
        aria-label="القائمة الرئيسية"
        className="sj-no-scrollbar -mx-1 flex min-h-0 flex-1 flex-col gap-10 overflow-y-auto px-1"
      >
        <div className="flex flex-col gap-4">
          {sectionLabel("القائمة")}
          <ul className="flex flex-col gap-4">{MAIN.map(renderItem)}</ul>
        </div>

        <div className="flex flex-col gap-4">
          {sectionLabel("عام")}
          <ul className="flex flex-col gap-4">
            {GENERAL.map(renderItem)}
            <li className={cn(slim && "flex justify-center")}>
              <button
                type="button"
                onClick={logout}
                disabled={loggingOut}
                aria-busy={loggingOut}
                aria-label={slim ? "تسجيل الخروج" : undefined}
                title={slim ? "تسجيل الخروج" : undefined}
                className={cn(itemBase, "w-full", slim && itemSlim, itemIdle, "disabled:cursor-wait disabled:opacity-60")}
              >
                <LogoutIcon className="size-6 shrink-0 text-icon" />
                {!slim && <span className="truncate">{loggingOut ? "جارٍ تسجيل الخروج..." : "تسجيل الخروج"}</span>}
              </button>
            </li>
          </ul>
        </div>
      </nav>
    </aside>
  );
}
