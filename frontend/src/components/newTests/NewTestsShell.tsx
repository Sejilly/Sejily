'use client'

import type { ReactNode } from 'react'
import { usePathname } from 'next/navigation'

const SIZE = 78
const STROKE = 7.8
const RADIUS = (SIZE - STROKE) / 2
const CIRCUMFERENCE = 2 * Math.PI * RADIUS

function StepRing({ step, total = 2 }: { step: number; total?: number }) {
    const progress = Math.min(Math.max(step / total, 0), 1)
    return (
        <div
            className="relative size-[68px] shrink-0 sm:size-[78px]"
            role="progressbar"
            aria-valuemin={1}
            aria-valuemax={total}
            aria-valuenow={step}
            aria-label={`الخطوة ${step} من ${total}`}
        >
            <svg width="100%" height="100%" viewBox={`0 0 ${SIZE} ${SIZE}`} className="-rotate-90" aria-hidden="true">
                <circle cx={SIZE / 2} cy={SIZE / 2} r={RADIUS} fill="none" stroke="#D9E5EF" strokeWidth={STROKE} />
                <circle
                    cx={SIZE / 2} cy={SIZE / 2} r={RADIUS} fill="none" stroke="#2B6CB0" strokeWidth={STROKE}
                    strokeDasharray={CIRCUMFERENCE} strokeDashoffset={CIRCUMFERENCE * (1 - progress)}
                    className="transition-[stroke-dashoffset] duration-300"
                />
            </svg>
            <p dir="rtl" className="absolute inset-0 flex flex-col items-center justify-center text-center text-[11px] font-semibold leading-4 text-ink sm:text-xs">
                <span>الخطوة</span>
                <span>{step} من {total}</span>
            </p>
        </div>
    )
}

export function NewTestsShell({ children }: { children: ReactNode }) {
    const pathname = usePathname()
    const currentStep = pathname.includes('/step2') ? 2 : 1
    const description = currentStep === 1
        ? 'أدخل بيانات المريض و ارفع ملفات التحاليل أو الأشعة (بحد أقصى 5 ملفات PDF)'
        : 'راجع بيانات المريض والملفات المرفقة قبل تأكيد الإرسال للمريض.'

    return (
        <div dir="rtl" className="mx-auto flex w-full min-w-0 max-w-[1120px] flex-col gap-5 sm:gap-8">
            <header className="flex min-w-0 flex-col-reverse gap-4 sm:flex-row sm:items-center sm:justify-between sm:gap-6">
                <div className="min-w-0">
                    <h1 className="text-xl font-bold leading-8 text-ink sm:text-2xl">إرسال فحص جديد</h1>
                    <p className="mt-1 max-w-3xl text-sm leading-6 text-secondary sm:text-base">{description}</p>
                </div>
                <div className="flex min-w-0 shrink-0 items-center gap-3 sm:gap-4">
                    <StepRing step={currentStep} />
                    <div className="flex min-w-0 flex-col gap-1">
                        <p className="text-sm font-semibold text-ink sm:text-base">{currentStep === 1 ? 'بيانات الفحص' : 'مراجعة وتأكيد'}</p>
                        <span className="text-xs leading-5 text-secondary sm:text-sm">{currentStep === 1 ? 'التالي: مراجعة وتأكيد' : 'التالي: إتمام الإرسال'}</span>
                    </div>
                </div>
            </header>
            {children}
        </div>
    )
}
