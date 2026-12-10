"use client";

import { useEffect, useState, type ReactNode } from "react";
import { usePathname } from "next/navigation";
import { Sidebar } from "./Sidebar";
import { Topbar, type Crumb } from "./Topbar";
import { PushSetup } from "@/components/notifications/PushSetup";
import { NotificationClickSync } from "@/components/notifications/NotificationClickSync";
import { ROUTES } from "@/lib/routes";
import { useMediaQuery } from "@/lib/hooks/useMediaQuery";

const NEW_TESTS_PREFIX = "/lab-results/new-tests";

const TITLES: Array<[string, string]> = [
    [NEW_TESTS_PREFIX, "إرسال فحص جديد"],
    [ROUTES.labResults, "سجل الفحوصات"],
];

const LAB_RESULTS_LABEL = "سجل الفحوصات";

function crumbsFor(path: string): Crumb[] | undefined {
    const p = path.replace(/\/+$/, "");
    if (p === NEW_TESTS_PREFIX || p.startsWith(`${NEW_TESTS_PREFIX}/`)) {
        return [
            { label: LAB_RESULTS_LABEL, href: ROUTES.labResults },
            { label: "إرسال فحص جديد" },
        ];
    }
    return undefined;
}

function titleFor(path: string) {
    const p = path.replace(/\/+$/, "");
    return TITLES.find(([prefix]) => p === prefix || p.startsWith(`${prefix}/`))?.[1] ?? "سجل الفحوصات";
}

export function LabResultsShell({ children }: { children: ReactNode }) {
    const pathname = usePathname();
    const compact = useMediaQuery("(max-width: 1279px)");
    const isDesktop = useMediaQuery("(min-width: 1024px)");
    const [userCollapsed, setUserCollapsed] = useState<boolean | null>(null);
    const collapsed = userCollapsed ?? compact;
    const [mobileOpen, setMobileOpen] = useState(false);

    useEffect(() => {
    const mediaQuery = window.matchMedia("(min-width: 1024px)");

    const handleChange = (event: MediaQueryListEvent) => {
        if (event.matches) {
        setMobileOpen(false);
        }
    };

    mediaQuery.addEventListener("change", handleChange);

    return () => {
        mediaQuery.removeEventListener("change", handleChange);
    };
}, []);

    useEffect(() => {
        if (!mobileOpen) return;
        const onKey = (e: KeyboardEvent) => e.key === "Escape" && setMobileOpen(false);
        document.addEventListener("keydown", onKey);
        const prev = document.body.style.overflow;
        document.body.style.overflow = "hidden";
        return () => {
        document.removeEventListener("keydown", onKey);
        document.body.style.overflow = prev;
        };
    }, [mobileOpen]);

    return (
    <div className="flex min-h-dvh bg-white">
        <div className="sticky top-0 hidden h-dvh shrink-0 lg:block">
            <Sidebar collapsed={collapsed} onToggle={() => setUserCollapsed(!collapsed)} />
        </div>

        {mobileOpen && (
            <div className="fixed inset-0 z-40 lg:hidden" role="dialog" aria-modal="true" aria-label="القائمة الرئيسية">
                <div className="sj-fade-in absolute inset-0 bg-ink/40" onClick={() => setMobileOpen(false)} aria-hidden />
                <div className="sj-drawer-in absolute inset-y-0 right-0 max-w-[85vw]">
                    <Sidebar mobile collapsed={false} onToggle={() => {}} onNavigate={() => setMobileOpen(false)} />
                </div>
            </div>
        )}

        <div className="flex min-w-0 flex-1 flex-col">
            <Topbar title={titleFor(pathname)} crumbs={crumbsFor(pathname)} onMenu={() => setMobileOpen(true)} />
                <main className="min-w-0 w-full flex-1 bg-[#F8FAFC] px-3 py-4 pb-[max(1.25rem,env(safe-area-inset-bottom))] sm:px-6 sm:py-6 lg:px-8">
                <PushSetup message="فعّل إشعارات المتصفح لتصلك فور حدوثها إشعارات رفض المريض للملفات وانتهاء مهلة التحقق، حتى لو الصفحة مقفولة." />
                <NotificationClickSync />
                {children}
                </main>
        </div>
    </div>
    );
}