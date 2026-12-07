'use client'

import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { useRouter } from 'next/navigation'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/Select'
import { CalendarIcon } from '@/components/icons'
import { ar } from 'date-fns/locale'
import { TextInput } from '@/components/ui/TextInput'
import { Button } from '@/components/ui/Button'
import { ComboBox, type ComboOption } from '@/components/ui/ComboBox'
import { useNewTests, type ExamDraft } from '@/components/newTests/NewTestsContext'
import {
    EXAM_SUGGESTIONS, findExamSuggestion, normalizeExamText, examTypeLabel, type ExamType,
} from '@/features/newTests/examCatalog'
import { toEnglishDigits } from '@/features/auth/lib/validators'

const MAX_FILES = 5
const TODAY = new Date(Date.now() - new Date().getTimezoneOffset() * 60_000).toISOString().slice(0, 10)
const LOCAL_FILE_ERRORS = [
    'يجب رفع ملف من النوع pdf فقط',
    'حجم الملف أكبر من المسموح (10MB)',
    'عدد صفحات الملف أكبر من المسموح (20 صفحة)',
]

function SectionHeading({ number, title, subtitle, trailing }: {
    number: string
    title: string
    subtitle: string
    trailing?: ReactNode
}) {
    return (
        <div className="grid w-full min-w-0 grid-cols-[44px_minmax(0,1fr)] items-start gap-x-3 gap-y-2 sm:flex sm:items-center sm:justify-between sm:gap-4">
            <span className="grid size-11 shrink-0 place-items-center rounded-lg bg-[#F1F5F9] text-xl font-bold text-brand-blue sm:size-[52px] sm:text-2xl">{number}</span>
            <div className="min-w-0 sm:flex-1">
                <h2 className="text-lg font-semibold leading-7 text-ink sm:text-xl">{title}</h2>
                <p className="mt-1.5 text-sm leading-[22px] text-secondary sm:mt-2">{subtitle}</p>
            </div>
            {trailing && <div className="col-start-2 min-w-0 max-w-full justify-self-start sm:shrink-0">{trailing}</div>}
        </div>
    )
}

function UploadIcon() {
    return (
        <svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M7 18a4.5 4.5 0 0 1-.6-8.96A6 6 0 0 1 18 9.5a4 4 0 0 1-.5 8.5" />
            <path d="M12 21v-8m0 0-3 3m3-3 3 3" />
        </svg>
    )
}

function PdfIcon({ faded }: { faded?: boolean }) {
    return (
        <span className={`grid h-11 w-[41px] shrink-0 place-items-center rounded-lg bg-[#F8FAFC] text-[#EF5350] ${faded ? 'opacity-40' : ''}`} aria-hidden="true">
            <svg width="25" height="28" viewBox="0 0 24 26" fill="none">
                <path d="M5 1.5h9l5 5v17A1.5 1.5 0 0 1 17.5 25h-11A1.5 1.5 0 0 1 5 23.5v-20A2 2 0 0 1 7 1.5Z" stroke="currentColor" strokeWidth="1.4" />
                <path d="M14 1.8v5h5" stroke="currentColor" strokeWidth="1.4" />
                <path d="M3 14h18v6H3z" fill="currentColor" />
                <text x="12" y="18.5" textAnchor="middle" fontSize="5.7" fontWeight="700" fill="white">PDF</text>
            </svg>
        </span>
    )
}

function formatMB(bytes: number) {
    const mb = bytes / (1024 * 1024)
    return mb >= 0.1 ? `${mb.toFixed(1)} ميجابايت` : `${Math.max(1, Math.round(bytes / 1024))} كيلوبايت`
}

function ExamFileCard({ exam, index, attempted }: { exam: ExamDraft; index: number; attempted: boolean }) {
    const { updateExam, removeExam, selectExamFile, retryExamUpload, exams, doctorType } = useNewTests()
    const known = findExamSuggestion(exam.examName)
    const resolvedType: ExamType | '' = doctorType ?? known?.type ?? (exam.examName.trim() ? 'Analysis' : '')
    const isRadiology = resolvedType === 'Radiology'
    const inputId = `exam-file-${exam.id}`
    const retryable = exam.uploadStatus === 'failed' && !!exam.uploadError && !LOCAL_FILE_ERRORS.includes(exam.uploadError)
    const nameOptions = useMemo<ComboOption[]>(
        () => EXAM_SUGGESTIONS
            .filter((item) => !doctorType || item.type === doctorType)
            .map((item) => ({ label: item.label, group: doctorType ? undefined : examTypeLabel(item.type) })),
        [doctorType],
    )
    const total = formatMB(exam.fileSize)
    const progress = exam.uploadStatus === 'uploaded' ? exam.fileSize : exam.uploadedBytes
    const failed = exam.uploadStatus === 'failed'
    const nameError = attempted && !exam.examName.trim() ? 'اسم الفحص مطلوب' : undefined
    const dateError = attempted && !exam.procedureDate ? 'تاريخ إجراء الفحص مطلوب' : undefined
    const fileError = attempted && exam.uploadStatus === 'empty' ? 'يجب رفع ملف PDF' : undefined

    return (
        <section className="flex min-w-0 flex-col gap-6 rounded-[20px] border border-[#E2E8F0] bg-[#F8FAFC] p-3 sm:gap-8 sm:p-6" aria-labelledby={`exam-title-${exam.id}`}>
            <div className="flex items-center justify-between gap-3">
                <h3 id={`exam-title-${exam.id}`} className="text-lg font-semibold leading-7 text-ink">بيانات الملف {index + 1}</h3>
                {exams.length > 1 && (
                    <button
                        type="button"
                        onClick={() => removeExam(exam.id)}
                        className="inline-flex shrink-0 items-center gap-1.5 rounded-lg px-2 py-1.5 text-sm text-danger transition-colors hover:bg-red-50"
                    >
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M4 7h16M10 11v6m4-6v6M5.5 7l1 14h11l1-14M9 7V4h6v3" /></svg>
                        حذف الملف
                    </button>
                )}
            </div>

            <div className="flex flex-col gap-5">
                <div className="grid grid-cols-1 gap-5 md:grid-cols-3">
                    <Field id={`${inputId}-type`} label="نوع الفحص" required>
                        <TextInput
                            id={`${inputId}-type`}
                            value={resolvedType ? examTypeLabel(resolvedType) : ''}
                            placeholder="أشعة أو تحاليل طبية"
                            readOnly
                        />
                    </Field>
                    <Field id={`${inputId}-name`} label="اسم الفحص" required error={nameError}>
                        <ComboBox
                            id={`${inputId}-name`}
                            invalid={Boolean(nameError)}
                            value={exam.examName}
                            placeholder="مثال: صورة دم كاملة CBC"
                            options={nameOptions}
                            normalize={normalizeExamText}
                            onChange={(text) => {
                                const match = findExamSuggestion(text)
                                updateExam(exam.id, {
                                    examName: text,
                                    examType: doctorType ?? match?.type ?? (text.trim() ? 'Analysis' : ''),
                                })
                            }}
                        />
                    </Field>
                    <Field id={`${inputId}-date`} label="تاريخ إجراء الفحص" required error={dateError}>
                        <TextInput
                            id={`${inputId}-date`}
                            invalid={Boolean(dateError)}
                            type="text"
                            placeholder="اليوم/الشهر/السنة"
                            endAdornment={<CalendarIcon className="size-5" />}
                            datePicker={{
                                selected: exam.procedureDate ? new Date(`${exam.procedureDate}T00:00:00`) : null,
                                onChange: (date) => updateExam(exam.id, {
                                    procedureDate: date
                                        ? [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
                                        : '',
                                }),
                                dateFormat: 'dd/MM/yyyy',
                                locale: ar,
                                calendarStartDay: 6,
                                maxDate: new Date(),
                            }}
                        />
                    </Field>
                </div>
                {isRadiology && (
                    <div className="grid grid-cols-1 gap-5 md:grid-cols-3">
                        <Field id={`${inputId}-bodypart`} label="الجزء المفحوص" optional>
                            <TextInput
                                id={`${inputId}-bodypart`}
                                value={exam.bodyPart}
                                placeholder="مثال: الصدر"
                                onChange={(event) => updateExam(exam.id, { bodyPart: event.target.value })}
                            />
                        </Field>
                    </div>
                )}

                {exam.uploadStatus === 'empty' ? (
                    <div>
                    <div className={`rounded-xl border border-dashed p-5 text-center transition-colors sm:p-8 ${fileError ? 'border-danger bg-red-50/40' : 'border-[#94A3B8] hover:border-brand-blue hover:bg-blue-50/30'}`}>

                        <label htmlFor={inputId} className="flex cursor-pointer flex-col items-center justify-center gap-5">
                            <span className="text-[#64748B]"><UploadIcon /></span>
                            <span className="flex flex-col gap-2">
                                <span className="text-base font-semibold leading-6 text-ink">اضغط لاختيار ملف PDF</span>
                                <span className="text-sm leading-[22px] text-secondary">بحيث لا يتخطى حجم الملف 10MB</span>
                            </span>
                        </label>
                        <input
                            id={inputId}
                            type="file"
                            accept="application/pdf,.pdf"
                            className="sr-only"
                            onChange={(event) => {
                                const file = event.target.files?.[0] ?? null
                                void selectExamFile(exam.id, file)
                                event.currentTarget.value = ''
                            }}
                        />
                    </div>
                    {fileError && <p id={`${inputId}-error`} role="alert" className="mt-2 text-xs text-danger">{fileError}</p>}
                    </div>
                ) : (
                    <div id={`${inputId}-row`} tabIndex={-1} className="flex min-w-0 flex-col items-stretch gap-2 rounded-lg border-[0.75px] border-[#E2E8F0] bg-white p-3 outline-none min-[480px]:flex-row min-[480px]:items-center min-[480px]:justify-between sm:gap-3 sm:pe-5">
                        <div className="flex min-w-0 flex-1 items-center gap-2 sm:gap-3">
                            <PdfIcon faded={failed} />
                            <div className="min-w-0">
                                <p className={`truncate text-sm font-semibold leading-5 underline ${failed ? 'text-[#94A3B8]' : 'text-ink'}`} title={exam.fileName}>{exam.fileName}</p>
                                <p className="flex min-w-0 flex-wrap items-center gap-x-1 text-xs leading-5 sm:text-sm sm:leading-[22px]">
                                    <span dir="rtl" className={failed ? 'text-[#94A3B8]' : 'text-secondary'}>
                                        {exam.uploadStatus === 'uploaded' ? total : formatMB(progress)}/{total}
                                    </span>
                                    <span className={failed ? 'text-[#94A3B8]' : 'text-secondary'}>.</span>
                                    {exam.uploadStatus === 'uploaded' && (
                                        <span role="status" className="inline-flex items-center gap-1 text-emerald-700">
                                            <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true"><circle cx="8" cy="8" r="7" fill="currentColor" /><path d="m4.5 8 2.2 2.2 4.8-5" stroke="white" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" /></svg>
                                            تم رفع الملف بنجاح
                                        </span>
                                    )}
                                    {exam.uploadStatus === 'uploading' && <span role="status" className="text-brand-blue">جاري التحميل...</span>}
                                    {failed && (
                                        <span role="alert" className="inline-flex items-center gap-1 text-danger">
                                            <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true"><circle cx="8" cy="8" r="7" fill="currentColor" opacity=".85" /><path d="M8 4.5v4M8 10.8v.01" stroke="white" strokeWidth="1.6" strokeLinecap="round" /></svg>
                                            {exam.uploadError}
                                        </span>
                                    )}
                                </p>
                            </div>
                        </div>
                        <div className="flex shrink-0 items-center justify-end gap-1 self-end min-[480px]:self-auto sm:gap-2">
                            {failed && retryable && (
                                <button type="button" aria-label="إعادة المحاولة" title="إعادة المحاولة" onClick={() => void retryExamUpload(exam.id)} className="grid size-8 place-items-center rounded-lg text-danger transition-colors hover:bg-red-50">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M20 11a8 8 0 0 0-14.5-4.5L4 8M4 4v4h4M4 13a8 8 0 0 0 14.5 4.5L20 16m0 4v-4h-4" /></svg>
                                </button>
                            )}
                            <button type="button" aria-label="إزالة الملف" title="إزالة الملف" onClick={() => void selectExamFile(exam.id, null)} className="grid size-8 place-items-center rounded-lg text-[#64748B] transition-colors hover:bg-[#F1F5F9]">
                                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden="true"><path d="m6 6 12 12M18 6 6 18" /></svg>
                            </button>
                        </div>
                    </div>
                )}
            </div>
        </section>
    )
}

export default function NewTestsFirstStep() {
    const router = useRouter()
    const {
        nationalId, setNationalId, workplaceId, setWorkplaceId, workplaces, workplacesLoading,
        errors, clearError, exams, addExam, canContinue, busy, validateStep1, createDraft, cancelDraft, formError,
    } = useNewTests()
    const workplaceOptions = useMemo(() => workplaces.map((workplace) => ({ value: workplace.id, label: workplace.name })), [workplaces])
    const hasUploadInProgress = exams.some((exam) => exam.uploadStatus === 'uploading')
    const [attempted, setAttempted] = useState(false)

    useEffect(() => {
        if (new URLSearchParams(window.location.search).get('focus') !== 'national-id') return
        const input = document.getElementById('national-id') as HTMLInputElement | null
        input?.focus()
        input?.select()
    }, [])

    const focusField = (id: string) => {
        const el = document.getElementById(id)
        if (!el) return
        el.scrollIntoView({ block: 'center', behavior: 'smooth' })
        el.focus({ preventScroll: true })
    }

    const firstErrorId = (patientOk: boolean) => {
        if (!workplaceId) return 'workplace'
        if (!patientOk) return 'national-id'
        for (const exam of exams) {
            const base = `exam-file-${exam.id}`
            if (!exam.examName.trim()) return `${base}-name`
            if (!exam.procedureDate) return `${base}-date`
            if (exam.uploadStatus === 'empty') return base
            if (exam.uploadStatus === 'failed') return `${base}-row`
        }
        return null
    }

    const goNext = async () => {
        if (busy) return
        setAttempted(true)
        const patientOk = await validateStep1()
        const errorId = firstErrorId(patientOk)
        if (errorId) {
            focusField(errorId)
            return
        }
        if (hasUploadInProgress || !canContinue) return
        // Creates the Draft on the backend; the review screen shows what the server stored.
        if (!(await createDraft())) {
            document.getElementById('form-error')?.scrollIntoView({ block: 'center', behavior: 'smooth' })
            return
        }
        router.push('/lab-results/new-tests/step2')
    }

    return (
        <div className="flex w-full min-w-0 flex-col gap-5 sm:gap-6">
            <section className="min-w-0 rounded-xl border border-[#E2E8F0] bg-white p-3 sm:p-4 sm:px-8 sm:pb-10 sm:pt-8">
                <SectionHeading number="1" title="بيانات الإرسال" subtitle="معلومات أساسية لربط الفحوصات بحساب المريض." />
                <div className="mt-6 grid min-w-0 grid-cols-1 gap-4 sm:mt-8 md:grid-cols-2 md:gap-5">
                    <Field id="workplace" label="جهة العمل" required error={errors.workplace}>
                        <Select
                            id="workplace"
                            name="workplace"
                            value={workplaceId}
                            placeholder={workplacesLoading ? 'جارٍ تحميل جهات العمل...' : 'اختر جهة العمل التي يتم الإرسال منها'}
                            disabled={workplacesLoading || workplaceOptions.length === 0}
                            invalid={Boolean(errors.workplace)}
                            options={workplaceOptions}
                            onChange={(event) => {
                                setWorkplaceId(event.target.value)
                                clearError('workplace')
                            }}
                        />
                        {!workplacesLoading && workplaceOptions.length === 0 && (
                            <p role="alert" className="mt-2 text-xs leading-5 text-danger">لا توجد جهة عمل مسجلة من نوع مركز أشعة وتحاليل.</p>
                        )}
                    </Field>
                    <Field id="national-id" label="الرقم القومي للمريض" required error={errors.nationalId}>
                        <TextInput
                            id="national-id"
                            name="nationalId"
                            numeric
                            maxLength={14}
                            value={nationalId}
                            invalid={Boolean(errors.nationalId)}
                            placeholder="أدخل الرقم القومي الخاص بالمريض"
                            onChange={(event) => {
                                setNationalId(toEnglishDigits(event.target.value).slice(0, 14))
                                clearError('nationalId')
                            }}
                        />
                    </Field>
                </div>
            </section>

            <section className="min-w-0 rounded-[20px] border border-[#E2E8F0] bg-white p-3 sm:p-8">
                <SectionHeading
                    number="2"
                    title="ملفات الفحص"
                    subtitle="يمكن رفع كحد أقصى 5 ملفات PDF"
                    trailing={<span dir="rtl" className="inline-flex max-w-full shrink-0 whitespace-nowrap rounded-lg bg-[#F1F5F9] px-3 py-2 text-xs leading-5 text-[#757E8A] sm:text-sm">{exams.filter((exam) => exam.file).length} / {MAX_FILES} ملفات</span>}
                />
                <div className="mt-6 flex min-w-0 flex-col gap-4 sm:mt-8 sm:gap-5">
                    {exams.map((exam, index) => <ExamFileCard key={exam.id} exam={exam} index={index} attempted={attempted} />)}
                    <button
                        type="button"
                        disabled={exams.length >= MAX_FILES}
                        onClick={addExam}
                        className="flex h-[50px] w-full items-center justify-center gap-2.5 rounded-lg border border-dashed border-brand-blue px-4 py-3 text-base font-semibold text-brand-blue transition-colors hover:bg-blue-50 disabled:cursor-not-allowed disabled:opacity-45"
                    >
                        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
                        إضافة ملف آخر
                    </button>
                </div>
            </section>

            {formError && (
                <div id="form-error" role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm leading-6 text-danger">{formError}</div>
            )}
            <div className="flex flex-col gap-3 pb-2 sm:flex-row sm:justify-end sm:gap-5">
                <Button
                    type="button"
                    variant="green"
                    disabled={busy}
                    onClick={goNext}
                    className="h-[50px] w-full rounded-xl text-base disabled:opacity-100 sm:w-[300px]"
                >
                    {busy ? 'جارٍ التحقق...' : 'التالي'}
                </Button>
                <Button type="button" variant="soft" onClick={() => { void cancelDraft(); router.push('/lab-results') }} className="h-[50px] w-full rounded-xl text-base sm:w-[150px]">
                    إلغاء
                </Button>
            </div>
        </div>
    )
}
