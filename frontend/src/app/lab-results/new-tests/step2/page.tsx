'use client'

import { useState, type ReactNode } from 'react'
import { useRouter } from 'next/navigation'
import { Button } from '@/components/ui/Button'
import { useNewTests } from '@/components/newTests/NewTestsContext'
import { FLASH_KEY } from '@/components/labResults/FlashToast'
import { NEW_TESTS_PREVIEW, PREVIEW_FILES, PREVIEW_PATIENT, PREVIEW_WORKPLACE } from '@/features/newTests/preview'

function PdfIcon() {
    return (
        <span className="grid h-11 w-[41px] shrink-0 place-items-center rounded-lg bg-[#F8FAFC] text-[#EF5350]" aria-hidden="true">
            <svg width="25" height="28" viewBox="0 0 24 26" fill="none">
                <path d="M5 1.5h9l5 5v17A1.5 1.5 0 0 1 17.5 25h-11A1.5 1.5 0 0 1 5 23.5v-20A2 2 0 0 1 7 1.5Z" stroke="currentColor" strokeWidth="1.4" />
                <path d="M14 1.8v5h5" stroke="currentColor" strokeWidth="1.4" />
                <path d="M3 14h18v6H3z" fill="currentColor" />
                <text x="12" y="18.5" textAnchor="middle" fontSize="5.7" fontWeight="700" fill="white">PDF</text>
            </svg>
        </span>
    )
}

function IconCircle({ children }: { children: ReactNode }) {
    return <span className="grid size-11 shrink-0 place-items-center rounded-full bg-[#F1F5F9] text-[#64748B]" aria-hidden="true">{children}</span>
}

function UserIcon() {
    return <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><circle cx="12" cy="8" r="3.4" /><path d="M5 20c.5-3.3 2.9-5.1 7-5.1s6.5 1.8 7 5.1" /></svg>
}

function IdIcon() {
    return <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><rect x="3" y="5" width="18" height="14" rx="2" /><circle cx="8" cy="11" r="2" /><path d="M5.5 16c.5-1.5 1.3-2.2 2.5-2.2s2 .7 2.5 2.2M13 10h5M13 14h5" /></svg>
}

function PlaceIcon() {
    return <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M19 10c0 5-7 11-7 11S5 15 5 10a7 7 0 1 1 14 0Z" /><circle cx="12" cy="10" r="2.3" /></svg>
}

function Divider() {
    return <span aria-hidden="true" className="hidden h-8 w-px shrink-0 bg-line lg:block" />
}

function formatDate(value: string) {
    const [y, m, d] = value.split('-')
    return y && m && d ? `${d}/${m}/${y}` : '—'
}

export default function NewTestsSecondStep() {
    const router = useRouter()
    const { draft, workplaceId, workplaces, doctorType, submitting, confirmSubmission, cancelDraft } = useNewTests()
    const [submitError, setSubmitError] = useState('')
    const [done, setDone] = useState(false)

    const preview = NEW_TESTS_PREVIEW && !draft
    const view = preview
        ? { name: PREVIEW_PATIENT.maskedName, nid: '*'.repeat(10) + PREVIEW_PATIENT.nationalId.slice(-4), workplace: PREVIEW_WORKPLACE, files: PREVIEW_FILES }
        : {
            name: draft?.patient.maskedName ?? '—',
            // Backend-masked value, shown as returned.
            nid: draft?.patient.maskedNationalId ?? '—',
            workplace: workplaces.find((item) => item.id === workplaceId)?.name ?? '—',
            files: (draft?.files ?? []).map((f) => ({
                id: f.fileId,
                fileName: f.originalFileName,
                examName: f.examName,
                procedureDate: f.procedureDate.slice(0, 10),
                bodyPart: f.bodyPart ?? '',
                examType: doctorType ?? 'Analysis',
            })),
        }

    const send = async () => {
        if (submitting || done) return
        setSubmitError('')
        if (!preview) {
            const result = await confirmSubmission()
            if (!result.ok) {
                setSubmitError(result.error)
                return
            }
        }

        setDone(true)
        try { sessionStorage.setItem(FLASH_KEY, 'تم إرسال الفحص بنجاح') } catch {}
        router.push('/lab-results')
    }

    if (!preview && !draft) {
        return (
            <section className="rounded-2xl border border-[#E2E8F0] bg-white p-6 text-center sm:p-10">
                <div className="mx-auto grid size-12 place-items-center rounded-full bg-amber-50 text-amber-700">
                    <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 8v4m0 4h.01M10.3 3.9 2.6 17.2A2 2 0 0 0 4.3 20h15.4a2 2 0 0 0 1.7-2.8L13.7 3.9a2 2 0 0 0-3.4 0Z" /></svg>
                </div>
                <h2 className="mt-4 text-lg font-semibold text-ink">بيانات المراجعة غير مكتملة</h2>
                <p className="mt-2 text-sm leading-6 text-secondary">ارجع إلى الخطوة السابقة وتأكد من بيانات المريض ورفع جميع ملفات الفحص بنجاح.</p>
                <Button type="button" variant="green" onClick={() => router.replace('/lab-results/new-tests/step1')} className="mx-auto mt-6 h-11 w-full max-w-xs">العودة إلى بيانات الفحص</Button>
            </section>
        )
    }

    return (
        <div className="flex w-full min-w-0 flex-col gap-5 sm:gap-8">
            <section className="flex min-w-0 flex-col gap-8 rounded-xl border border-[#E2E8F0] bg-white p-3 sm:gap-12 sm:px-8 sm:pb-10 sm:pt-8">
                <div className="flex min-w-0 flex-col gap-6">
                    <h2 className="text-xl font-semibold leading-7 text-ink">بيانات الفحص</h2>
                    <div className="flex min-w-0 flex-col gap-5 rounded-xl bg-[#F8FAFC] p-3 sm:p-4 lg:flex-row lg:items-center lg:justify-between lg:gap-8 lg:px-8 lg:pb-6 lg:pt-8">
                        <div className="flex min-w-0 flex-col gap-5 lg:flex-row lg:items-center lg:gap-8">
                            <div className="flex min-w-0 items-center gap-4">
                                <IconCircle><UserIcon /></IconCircle>
                                <div className="min-w-0">
                                    <p className="text-sm leading-[22px] text-secondary">اسم المريض</p>
                                    <p className="mt-1 truncate text-base leading-[26px] text-ink">{view.name}</p>
                                </div>
                            </div>
                            <Divider />
                            <div className="flex min-w-0 items-center gap-4">
                                <IconCircle><IdIcon /></IconCircle>
                                <div className="min-w-0">
                                    <p className="text-sm leading-[22px] text-secondary">الرقم القومي</p>
                                    <p dir="ltr" className="mt-1 text-start text-sm leading-[22px] text-ink">{view.nid}</p>
                                </div>
                            </div>
                            <Divider />
                            <div className="flex min-w-0 items-center gap-4">
                                <IconCircle><PlaceIcon /></IconCircle>
                                <div className="min-w-0">
                                    <p className="text-sm leading-[22px] text-secondary">جهة عملي</p>
                                    <p className="mt-1 truncate text-sm leading-[22px] text-ink">{view.workplace}</p>
                                </div>
                            </div>
                        </div>
                        <button
                            type="button"
                            onClick={() => { void cancelDraft(); router.push('/lab-results/new-tests/step1?focus=national-id') }}
                            className="inline-flex h-8 w-fit shrink-0 items-center justify-center gap-2 rounded-lg border border-line bg-[#F8FAFC] px-3 text-sm text-secondary transition-colors hover:bg-white"
                        >
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="m14 5 5 5M4 20l4.5-1 10-10a2.1 2.1 0 0 0-3-3l-10 10L4 20Z" /></svg>
                            تعديل الرقم القومي
                        </button>
                    </div>
                </div>

                <div className="flex min-w-0 flex-col gap-6">
                    <h2 className="text-xl font-semibold leading-7 text-ink">ملفات الفحص</h2>
                    <div className="flex flex-col gap-4">
                        {view.files.map((file) => (
                            <article key={file.id} className="flex min-w-0 flex-col items-start gap-3 rounded-lg border-[0.75px] border-[#E2E8F0] bg-white p-3 sm:flex-row sm:items-center sm:justify-between sm:gap-3 sm:py-3 sm:ps-3 sm:pe-5">
                                <div className="flex min-w-0 w-full items-center gap-3 sm:flex-1">
                                    <PdfIcon />
                                    <div className="min-w-0">
                                        <p className="truncate text-sm font-semibold leading-5 text-ink underline" title={file.fileName}>{file.fileName}</p>
                                        <p className="mt-0.5 flex min-w-0 flex-wrap items-center gap-x-1 text-xs leading-5 text-secondary sm:text-sm sm:leading-[22px]">
                                            <span>تاريخ إجراء الفحص</span><span aria-hidden="true">·</span><span dir="ltr" className="inline-block">{formatDate(file.procedureDate)}</span>
                                            {file.examType === 'Radiology' && file.bodyPart.trim() && <> · الجزء المفحوص: {file.bodyPart.trim()}</>}
                                        </p>
                                    </div>
                                </div>
                                <span className="inline-flex max-w-full shrink-0 items-center rounded-lg bg-[#F8FAFC] px-3 py-1 text-xs leading-[18px] text-secondary sm:max-w-[45%]" title={file.examName}>
                                    <span className="truncate">{file.examName.trim()}</span>
                                </span>
                            </article>
                        ))}
                    </div>
                </div>
            </section>

            {submitError && (
                <div role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm leading-6 text-danger">{submitError}</div>
            )}
            <div className="flex flex-col gap-3 pb-2 sm:flex-row sm:justify-end sm:gap-5">
                <Button type="button" variant="green" disabled={submitting || done} onClick={send} className="h-[50px] w-full rounded-xl text-base sm:w-[300px]">
                    {submitting || done ? 'جارٍ الإرسال...' : 'إرسال'}
                </Button>
                <Button type="button" variant="soft" disabled={submitting || done} onClick={() => { void cancelDraft(); router.push('/lab-results/new-tests/step1') }} className="h-[50px] w-full rounded-xl text-base sm:w-[150px]">السابق</Button>
            </div>
        </div>
    )
}
