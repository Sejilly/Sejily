import Image from "next/image";
import Link from "next/link";
import { Stepper } from "./Stepper";

const footerLinks = [
  { href: "/privacy", label: "سياسة الخصوصية" },
  { href: "/terms", label: "الشروط والأحكام" },
  { href: "/contact", label: "اتصل بنا" },
];

/** Responsive registration layout: stacked on mobile/tablet, split on desktop. */
export function RegisterShell({ children }: { children: React.ReactNode }) {
  return (
    <div className="grid min-h-dvh min-w-0 grid-cols-1 overflow-x-clip lg:grid-cols-[minmax(270px,31%)_minmax(0,1fr)]">
      <aside className="relative z-10 min-w-0 bg-white px-3 pb-4 pt-4 shadow-[4px_0_25px_0_#0000000D] sm:px-6 sm:py-5 lg:sticky lg:top-0 lg:flex lg:h-dvh lg:flex-col lg:overflow-y-auto lg:px-8 lg:py-8 xl:px-12 2xl:px-14">
        <div className="mx-auto w-full max-w-4xl lg:mx-0 lg:max-w-none">
          <Image
            src="/Sejily/logo.svg"
            alt="سجلّي"
            width={120}
            height={40}
            priority
            className="h-7 w-auto sm:h-8 lg:h-9"
          />
          <h1 className="mt-3 text-lg font-bold leading-7 text-ink sm:mt-4 sm:text-xl lg:mt-10 lg:text-2xl">
            إنشاء حساب جديد
          </h1>
          <p className="mt-1 max-w-xl text-xs leading-5 text-ink sm:mt-2 sm:text-sm sm:leading-6 lg:text-base">
            يرجى ملء البيانات التالية بدقة لإنشاء حسابك.
          </p>
          <div className="mt-3 sm:mt-4 lg:mt-9">
            <Stepper />
          </div>
        </div>
      </aside>

      <div className="flex min-w-0 flex-col bg-surface px-3 py-4 sm:px-6 sm:py-6 md:px-8 lg:px-10 lg:py-8 xl:px-12 2xl:px-14">
        <p className="self-end text-xs leading-6 text-ink/70 sm:text-sm">
          لديك حساب بالفعل؟{" "}
          <Link href="/" className="font-semibold text-brand-blue hover:underline">
            تسجيل الدخول
          </Link>
        </p>

        <main className="mx-auto w-full max-w-3xl min-w-0 flex-1 py-4 sm:py-6 lg:pt-10">
          {children}
        </main>

        <footer className="flex flex-wrap items-center justify-center gap-x-2.5 gap-y-2 pt-5 text-xs text-muted sm:justify-end sm:gap-x-3 lg:pt-6">
          {footerLinks.map((l, i) => (
            <span key={l.href} className="flex items-center gap-2">
              {i > 0 && <span aria-hidden className="text-disabled">•</span>}
              <Link href={l.href} className="text-[11px] font-semibold text-disabled hover:text-ink hover:underline sm:text-xs">
                {l.label}
              </Link>
            </span>
          ))}
        </footer>
      </div>
    </div>
  );
}
