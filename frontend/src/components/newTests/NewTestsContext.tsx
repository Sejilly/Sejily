'use client'

import {
    createContext,
    useCallback,
    useContext,
    useEffect,
    useMemo,
    useRef,
    useState,
    type ReactNode,
} from 'react'
import type { LookupPatientResult, PatientLookup, Workplace } from '@/features/access/types'
import { cancelExamDraft, confirmExamSubmission, createExamDraft, getInitialData, type CenterExamDraft, type ConfirmExamResponse } from '@/lib/api/centerExams'
import { ApiError } from '@/lib/api/client'
import { getDoctorExamType } from '@/lib/auth/role'
import { lookupPatient } from '@/lib/api/access'
import type { ExamType } from '@/features/newTests/examCatalog'
import { NEW_TESTS_PREVIEW, PREVIEW_WORKPLACES, mockConfirm, mockCreateDraft, mockLookupPatient } from '@/features/newTests/preview'

export const NATIONAL_ID_REQUIRED = 'الرقم القومي مطلوب'
export const NATIONAL_ID_INVALID = 'رقم قومي خاطئ، يرجى إعادة الإدخال'
export const NATIONAL_ID_NOT_REGISTERED = 'هذا المستخدم غير مسجل على النظام'
export const NATIONAL_ID_SELF = 'لا يمكن إرسال ملف لحسابك الشخصي'
export const WORKPLACE_REQUIRED = 'جهة العمل مطلوبة'
const GENERIC = 'حدث خطأ غير متوقع، يرجى المحاولة مرة أخرى'

export type UploadStatus = 'empty' | 'uploading' | 'uploaded' | 'failed'

export type ExamDraft = {
    id: number
    examName: string
    examType: ExamType | ''
    procedureDate: string
    bodyPart: string
    file: File | null
    fileName: string
    fileSize: number
    uploadedBytes: number
    uploadStatus: UploadStatus
    uploadError?: string
}

type Errors = { nationalId?: string; workplace?: string }
type SubmitResult =
    | { ok: true; response: ConfirmExamResponse }
    | { ok: false; error: string }

type Ctx = {
    nationalId: string
    setNationalId: (v: string) => void
    workplaceId: string
    setWorkplaceId: (v: string) => void
    workplaces: Workplace[]
    workplacesLoading: boolean
    errors: Errors
    clearError: (k: keyof Errors) => void
    busy: boolean
    patient: PatientLookup | null
    exams: ExamDraft[]
    addExam: () => void
    updateExam: (id: number, patch: Partial<Pick<ExamDraft, 'examName' | 'examType' | 'procedureDate' | 'bodyPart'>>) => void
    removeExam: (id: number) => void
    selectExamFile: (id: number, file: File | null) => Promise<void>
    retryExamUpload: (id: number) => Promise<void>
    canContinue: boolean
    submitting: boolean
    submission: ConfirmExamResponse | null
    doctorType: ExamType | null
    draft: CenterExamDraft | null
    formError: string
    validateStep1: () => Promise<boolean>
    createDraft: () => Promise<boolean>
    cancelDraft: () => Promise<void>
    confirmSubmission: () => Promise<SubmitResult>
}

const NewTestsContext = createContext<Ctx | null>(null)
const MAX_FILES = 5
const MAX_FILE_BYTES = 10 * 1024 * 1024
const ALLOWED_WORKPLACE_TYPES = new Set(['RadiologyAndLaboratoryCenter'])

function errorText(error: unknown) {
    if (error instanceof ApiError) return error.messages.join(' • ') || GENERIC
    return GENERIC
}

function emptyExam(id: number): ExamDraft {
    return {
        id,
        examName: '',
        examType: '',
        procedureDate: '',
        bodyPart: '',
        file: null,
        fileName: '',
        fileSize: 0,
        uploadedBytes: 0,
        uploadStatus: 'empty',
    }
}

function todayAsInputValue() {
    const now = new Date()
    const offset = now.getTimezoneOffset()
    return new Date(now.getTime() - offset * 60_000).toISOString().slice(0, 10)
}

async function inspectPdf(file: File): Promise<{ isPdf: boolean; pageCount: number | null }> {
    try {
        const bytes = new Uint8Array(await file.arrayBuffer())
        const source = new TextDecoder('latin1').decode(bytes)
        const isPdf = source.startsWith('%PDF-')
        if (!isPdf) return { isPdf: false, pageCount: null }

        const pageObjects = source.match(/\/Type\s*\/Page\b/g)
        if (pageObjects?.length) return { isPdf: true, pageCount: pageObjects.length }

        const counts = [...source.matchAll(/\/Count\s+(\d+)/g)].map((match) => Number(match[1]))
        return { isPdf: true, pageCount: counts.length ? Math.max(...counts) : null }
    } catch {
        return { isPdf: false, pageCount: null }
    }
}

function mapLookupError(result: Extract<LookupPatientResult, { ok: false }>) {
    if (result.reason === 'not_found') return NATIONAL_ID_NOT_REGISTERED
    if (result.reason === 'self') return NATIONAL_ID_SELF
    if (result.reason === 'invalid') return NATIONAL_ID_INVALID
    if (result.reason === 'forbidden') return 'ليس لديك صلاحية لإرسال ملفات من جهة العمل المحددة'
    return GENERIC
}

export function NewTestsProvider({ children }: { children: ReactNode }) {
    const [nationalId, setNationalIdState] = useState('')
    const [workplaceId, setWorkplaceIdState] = useState('')
    const [workplaces, setWorkplaces] = useState<Workplace[]>(NEW_TESTS_PREVIEW ? PREVIEW_WORKPLACES : [])
    const [workplacesLoading, setWorkplacesLoading] = useState(!NEW_TESTS_PREVIEW)
    const [errors, setErrors] = useState<Errors>({})
    const [busy, setBusy] = useState(false)
    const [patient, setPatient] = useState<PatientLookup | null>(null)
    const [exams, setExams] = useState<ExamDraft[]>([emptyExam(1)])
    const [submitting, setSubmitting] = useState(false)
    const [submission, setSubmission] = useState<ConfirmExamResponse | null>(null)
    const [nextExamId, setNextExamId] = useState(2)
    const [doctorType, setDoctorType] = useState<ExamType | null>(null)
    const [draft, setDraft] = useState<CenterExamDraft | null>(null)
    const [formError, setFormError] = useState('')
    const draftRef = useRef<CenterExamDraft | null>(null)
    draftRef.current = draft

    useEffect(() => { setDoctorType(getDoctorExamType()) }, [])

    useEffect(() => () => {
        const d = draftRef.current
        if (d) void cancelExamDraft(d.submissionId).catch(() => {})
    }, [])

    useEffect(() => {
        if (NEW_TESTS_PREVIEW) return
        let alive = true
        setWorkplacesLoading(true)
        ;getInitialData()
            .then((init) => {
                if (!alive) return
                if (init.examType) setDoctorType(init.examType)
                const eligible: Workplace[] = init.workplaces
                    .filter((item) => !item.type || ALLOWED_WORKPLACE_TYPES.has(item.type))
                    .map((item) => ({ id: item.id, name: item.name, supportsEmergencyAccess: false, workplaceType: item.type }))
                setWorkplaces(eligible)
                if (eligible.length === 1) setWorkplaceIdState((current) => current || eligible[0].id)
            })
            .catch(() => {
                if (alive) setWorkplaces([])
            })
            .finally(() => {
                if (alive) setWorkplacesLoading(false)
            })
        return () => { alive = false }
    }, [])

    const setNationalId = useCallback((value: string) => {
        setNationalIdState(value)
        setPatient(null)
        setSubmission(null)
    }, [])

    const setWorkplaceId = useCallback((value: string) => {
        setWorkplaceIdState(value)
        setPatient(null)
        setSubmission(null)
    }, [])

    const clearError = useCallback((key: keyof Errors) => {
        setErrors((previous) => ({ ...previous, [key]: undefined }))
    }, [])

    const addExam = useCallback(() => {
        setExams((current) => {
            if (current.length >= MAX_FILES) return current
            return [...current, emptyExam(nextExamId)]
        })
        setNextExamId((current) => current + 1)
    }, [nextExamId])

    const updateExam = useCallback((id: number, patch: Partial<Pick<ExamDraft, 'examName' | 'examType' | 'procedureDate' | 'bodyPart'>>) => {
        setExams((current) => current.map((exam) => exam.id === id ? { ...exam, ...patch } : exam))
        setSubmission(null)
    }, [])

    const removeExam = useCallback((id: number) => {
        setExams((current) => {
            const remaining = current.filter((exam) => exam.id !== id)
            return remaining.length ? remaining : [emptyExam(nextExamId)]
        })
        if (exams.length === 1) setNextExamId((current) => current + 1)
        setSubmission(null)
    }, [exams.length, nextExamId])

    const uploadForExam = useCallback(async (id: number, file: File) => {
        const hasPdfExtension = file.name.toLowerCase().endsWith('.pdf')
        if (file.type && file.type !== 'application/pdf' && !hasPdfExtension) {
            setExams((current) => current.map((exam) => exam.id === id ? {
                ...exam, file, fileName: file.name, fileSize: file.size, uploadStatus: 'failed', uploadError: 'يجب رفع ملف من النوع pdf فقط',
            } : exam))
            return
        }
        if (file.size > MAX_FILE_BYTES) {
            setExams((current) => current.map((exam) => exam.id === id ? {
                ...exam, file, fileName: file.name, fileSize: file.size, uploadStatus: 'failed', uploadError: 'حجم الملف أكبر من المسموح (10MB)',
            } : exam))
            return
        }
        const pdfInspection = await inspectPdf(file)
        if (!pdfInspection.isPdf) {
            setExams((current) => current.map((exam) => exam.id === id ? {
                ...exam, file, fileName: file.name, fileSize: file.size, uploadStatus: 'failed', uploadError: 'يجب رفع ملف من النوع pdf فقط',
            } : exam))
            return
        }
        if (pdfInspection.pageCount !== null && pdfInspection.pageCount > 20) {
            setExams((current) => current.map((exam) => exam.id === id ? {
                ...exam, file, fileName: file.name, fileSize: file.size, uploadStatus: 'failed', uploadError: 'عدد صفحات الملف أكبر من المسموح (20 صفحة)',
            } : exam))
            return
        }

        setExams((current) => current.map((exam) => exam.id === id ? {
            ...exam, file, fileName: file.name, fileSize: file.size, uploadedBytes: file.size,
            uploadStatus: 'uploaded', uploadError: undefined,
        } : exam))
        setSubmission(null)
    }, [])

    const selectExamFile = useCallback(async (id: number, file: File | null) => {
        if (!file) {
            setExams((current) => current.map((exam) => exam.id === id ? {
                ...exam, file: null, fileName: '', fileSize: 0, uploadedBytes: 0,
                uploadStatus: 'empty', uploadError: undefined,
            } : exam))
            return
        }
        await uploadForExam(id, file)
    }, [uploadForExam])

    const retryExamUpload = useCallback(async (id: number) => {
        const row = exams.find((exam) => exam.id === id)
        if (row?.file) await uploadForExam(id, row.file)
    }, [exams, uploadForExam])

    const validateStep1 = useCallback(async () => {
        const local: Errors = {
            nationalId: !nationalId
                ? NATIONAL_ID_REQUIRED
                : /^\d{14}$/.test(nationalId)
                    ? undefined
                    : NATIONAL_ID_INVALID,
            workplace: workplaceId ? undefined : WORKPLACE_REQUIRED,
        }
        setErrors(local)
        if (local.nationalId || local.workplace) return false

        setBusy(true)
        try {
            const found = NEW_TESTS_PREVIEW ? await mockLookupPatient(nationalId) : await lookupPatient(nationalId, workplaceId, 'normal')
            if (found.ok) {
                setPatient(found.patient)
                return true
            }
            setPatient(null)
            setErrors({ nationalId: mapLookupError(found) })
            return false
        } finally {
            setBusy(false)
        }
    }, [nationalId, workplaceId])

    const canContinue = useMemo(() => {
        if (!/^\d{14}$/.test(nationalId) || !workplaceId || !workplaces.some((item) => item.id === workplaceId) || workplacesLoading) return false
        if (exams.length < 1 || exams.length > MAX_FILES) return false
        return exams.every((exam) =>
            !!exam.examName.trim() && !!(doctorType ?? exam.examType) && !!exam.procedureDate && exam.procedureDate <= todayAsInputValue() &&
            !!exam.file && exam.uploadStatus === 'uploaded'
        )
    }, [nationalId, workplaceId, workplaces, workplacesLoading, exams, doctorType])

    const cancelDraft = useCallback(async () => {
        const d = draftRef.current
        draftRef.current = null
        setDraft(null)
        if (!d || NEW_TESTS_PREVIEW) return
        try { await cancelExamDraft(d.submissionId) } catch { }
    }, [])

    const createDraft = useCallback(async () => {
        setFormError('')
        if (!patient || patient.nationalId !== nationalId || !workplaceId || !canContinue) return false
        const files = exams.map((exam) => {
            const type = doctorType ?? exam.examType
            return {
                file: exam.file as File,
                examName: exam.examName.trim(),
                procedureDate: exam.procedureDate,
                ...(type === 'Radiology' && exam.bodyPart.trim() ? { bodyPart: exam.bodyPart.trim() } : {}),
            }
        })
        setBusy(true)
        try {
            await cancelDraft()
            const created = NEW_TESTS_PREVIEW
                ? await mockCreateDraft(files)
                : await createExamDraft({ nationalId, workplaceId: Number(workplaceId), files })
            draftRef.current = created
            setDraft(created)
            return true
        } catch (error) {
            setFormError(errorText(error))
            return false
        } finally {
            setBusy(false)
        }
    }, [patient, nationalId, workplaceId, canContinue, exams, doctorType, cancelDraft])

    const confirmSubmission = useCallback(async (): Promise<SubmitResult> => {
        const d = draftRef.current
        if (!d) return { ok: false, error: 'يرجى استكمال بيانات المريض وجميع ملفات الفحص قبل الإرسال.' }
        setSubmitting(true)
        try {
            const response = NEW_TESTS_PREVIEW ? await mockConfirm() : await confirmExamSubmission(d.submissionId)
            draftRef.current = null
            setDraft(null)
            setSubmission(response)
            return { ok: true, response }
        } catch (error) {
            return { ok: false, error: errorText(error) }
        } finally {
            setSubmitting(false)
        }
    }, [])

    const value = useMemo(() => ({
        nationalId, setNationalId, workplaceId, setWorkplaceId, workplaces, workplacesLoading,
        errors, clearError, busy, patient, exams, addExam, updateExam, removeExam,
        selectExamFile, retryExamUpload, canContinue, submitting, submission,
        doctorType, draft, formError, createDraft, cancelDraft,
        validateStep1, confirmSubmission,
    }), [
        nationalId, setNationalId, workplaceId, setWorkplaceId, workplaces, workplacesLoading,
        errors, clearError, busy, patient, exams, addExam, updateExam, removeExam,
        selectExamFile, retryExamUpload, canContinue, submitting, submission,
        doctorType, draft, formError, createDraft, cancelDraft,
        validateStep1, confirmSubmission,
    ])

    return <NewTestsContext.Provider value={value}>{children}</NewTestsContext.Provider>
}

export function useNewTests() {
    const context = useContext(NewTestsContext)
    if (!context) throw new Error('useNewTests must be used inside NewTestsProvider')
    return context
}
