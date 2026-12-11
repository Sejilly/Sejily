"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { LabFilterBar } from "./LabFilterBar";
import { LabResultsTable } from "./LabResultsTable";
import { SubmissionDetailsModal } from "./SubmissionDetailsModal";
import { Toast, type ToastData } from "@/components/access/Toast";
import { normalizeArabic, parseUtc } from "@/features/access/format";
import type { LabFile, LabFilters, LabSubmission } from "@/features/labResults/types";
import { ApiError } from "@/lib/api/client";
import { fetchLabFile, getSubmissionDetails, listSubmissions } from "@/lib/api/labResults";
import { useAutoRefresh } from "@/lib/hooks/useAutoRefresh";
import { ROUTES } from "@/lib/routes";

const EMPTY_FILTERS: LabFilters = { query: "", sort: "", workplace: ""};
const LOAD_FAILED = "تعذر تحميل سجل الفحوصات.";
const FILES_FAILED = "تعذر تحميل ملفات هذه العملية.";
const OPEN_FAILED = "تعذر فتح الملف.";

/** Result of loading one submission. `row` lets a submission that is not in the table (yet) still be opened. */
type DetailsState = { id: string; row?: LabSubmission; files?: LabFile[]; error?: string };

export function LabResultsHistory() {
  const [submissions, setSubmissions] = useState<LabSubmission[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [reloadKey, setReloadKey] = useState(0);
  const [filters, setFilters] = useState<LabFilters>({ ...EMPTY_FILTERS });
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [toast, setToast] = useState<ToastData | null>(null);
  const [detailsState, setDetailsState] = useState<DetailsState | null>(null);
  const [detailsKey, setDetailsKey] = useState(0);
  const [openingFileId, setOpeningFileId] = useState<string | null>(null);

  const router = useRouter();
  const params = useSearchParams();
  const submissionParam = params.get("submission");
  const fileParam = params.get("file");

  const retry = useCallback(() => {
    setLoading(true);
    setLoadError("");
    setReloadKey((k) => k + 1);
  }, []);

  useEffect(() => {
    const ctrl = new AbortController();
    listSubmissions(ctrl.signal)
      .then((rows) => {
        setSubmissions(rows);
        setLoading(false);
      })
      .catch((e: unknown) => {
        if (e instanceof DOMException && e.name === "AbortError") return;
        setLoadError(e instanceof ApiError ? e.message : LOAD_FAILED);
        setLoading(false);
      });
    return () => ctrl.abort();
  }, [reloadKey]);

  // Silent background refresh (no spinner).
  useAutoRefresh(async () => {
    const rows = await listSubmissions();
    setSubmissions(rows);
    setLoadError("");
  });

  // Deep link from a notification: /lab-results?submission=ID opens that submission's files.
  // Derived from the URL (no effect); `dismissed` stops a closed modal from re-opening until the URL is cleared.
  const [dismissed, setDismissed] = useState<string | null>(null);
  if (!submissionParam && dismissed) setDismissed(null);

  // After a notification-opened popup is closed, keep its row highlighted for a few seconds.
  const [flashId, setFlashId] = useState<string | null>(null);
  const flashTimer = useRef<number | undefined>(undefined);
  useEffect(() => () => window.clearTimeout(flashTimer.current), []);

  const workplaceNames = useMemo(() => [...new Set(submissions.map((s) => s.workplace))], [submissions]);

  const rows = useMemo(() => {
    const q = normalizeArabic(filters.query);
    const out = submissions.filter(
      (s) =>
        (!filters.workplace || s.workplace === filters.workplace) &&
        (!q || normalizeArabic(s.patientName).includes(q)),
    );
    const time = (s: LabSubmission) => parseUtc(s.sentAt).getTime();
    out.sort((a, b) => (filters.sort === "oldest" ? time(a) - time(b) : time(b) - time(a)));
    return out;
  }, [submissions, filters]);

  const fromLink = submissionParam && submissionParam !== dismissed ? submissionParam : null;
  const targetId = selectedId ?? fromLink;
  const openedByLink = Boolean(fromLink) && !selectedId;

  const closeModal = useCallback(() => {
    if (openedByLink && targetId) {
      setFlashId(targetId);
      window.clearTimeout(flashTimer.current);
      flashTimer.current = window.setTimeout(() => setFlashId(null), 4000);
    }
    setSelectedId(null);
    setDetailsState(null);
    if (submissionParam) {
      setDismissed(submissionParam);
      router.replace(ROUTES.labResults);
    }
  }, [openedByLink, targetId, submissionParam, router]);

  // Files and their statuses come from the Details endpoint, loaded when a submission is opened.
  // Details also carry the row's own data, so a notification can open a submission that isn't in the table.
  useEffect(() => {
    if (!targetId) return;
    const ctrl = new AbortController();
    getSubmissionDetails(targetId, ctrl.signal)
      .then(({ files, ...row }) => setDetailsState({ id: targetId, row, files }))
      .catch((e: unknown) => {
        if (e instanceof DOMException && e.name === "AbortError") return;
        setDetailsState({ id: targetId, error: e instanceof ApiError ? e.message : FILES_FAILED });
      });
    return () => ctrl.abort();
  }, [targetId, detailsKey]);
  const details = detailsState?.id === targetId ? detailsState : null;
  const selected = submissions.find((s) => s.id === targetId) ?? details?.row ?? null;
  const activeId = selected?.id ?? null;

  // The link points at a submission this doctor can't open (deleted / not theirs): say so and clear the URL.
  const invalidLink = openedByLink && !selected && Boolean(details?.error);

  const activeToast: ToastData | null =
    toast ?? (invalidLink ? { message: "هذه العملية غير متاحة حالياً", tone: "error" } : null);
  const handleToastDone = useCallback(() => {
    setToast(null);
    if (invalidLink) router.replace(ROUTES.labResults);
  }, [invalidLink, router]);

  // Bring the row a notification points to into view (the popup opens over it).
  const highlightRowId = openedByLink ? targetId : flashId;
  useEffect(() => {
    if (!highlightRowId || loading) return;
    const el = [...document.querySelectorAll<HTMLElement>(`[data-submission-id="${highlightRowId}"]`)].find(
      (e) => e.offsetParent !== null,
    );
    el?.scrollIntoView({ block: "center", behavior: "smooth" });
  }, [highlightRowId, loading]);

  const retryDetails = useCallback(() => {
    setDetailsState(null);
    setDetailsKey((k) => k + 1);
  }, []);

  // The PDF is protected by the Bearer token, so it is downloaded with fetch and shown from a blob URL.
  const handleOpenFile = useCallback(
    async (file: LabFile) => {
      if (!activeId || openingFileId) return;
      // Open the tab inside the click itself (popup blockers allow that), then point it at the PDF once downloaded.
      const tab = window.open("", "_blank");
      tab?.document.write('<p dir="rtl" style="font-family:sans-serif;padding:24px">جارٍ تحميل الملف...</p>');
      setOpeningFileId(file.id);
      try {
        const blob = await fetchLabFile(activeId, file.id);
        const url = URL.createObjectURL(blob);
        if (tab) tab.location.href = url;
        else {
          const a = document.createElement("a"); // popup was blocked: fall back to a download
          a.href = url;
          a.download = file.name;
          a.click();
        }
        window.setTimeout(() => URL.revokeObjectURL(url), 10 * 60_000);
      } catch (e) {
        tab?.close();
        setToast({ message: e instanceof ApiError ? e.message : OPEN_FAILED, tone: "error" });
      } finally {
        setOpeningFileId(null);
      }
    },
    [activeId, openingFileId],
  );

  return (
    <div className="mx-auto w-full max-w-360 space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4 mb-10 mt-3 ">
        <div className="space-y-1.5">
          <h1 className="text-2xl font-bold text-ink">سجل الفحوصات</h1>
          <p className="text-base font-normal text-secondary">متابعة ملفات الفحوصات المُرسلة وحالة تحقق المريض منها</p>
        </div>
        <Link
          href={ROUTES.newTestsFirstStep}
          className="inline-flex h-11 items-center gap-2 rounded-xl bg-brand-green px-5 text-base font-semibold text-white transition-colors hover:bg-brand-green-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-green"
        >
        <svg width="20" height="20" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg">
        <path d="M19.0322 0.368568C18.6822 0.0185678 18.1772 -0.0914322 17.7172 0.0785678L0.81723 6.30357C0.34723 6.47357 0.0272294 6.90857 0.00222944 7.40857C-0.0277706 7.90857 0.24723 8.37357 0.69223 8.59357L7.43723 11.9636L10.8072 18.7086C11.0222 19.1336 11.4522 19.3986 11.9272 19.3986H11.9972C12.4972 19.3736 12.9272 19.0486 13.1022 18.5836L19.3222 1.68357C19.4922 1.21857 19.3822 0.718568 19.0322 0.368568ZM1.87723 7.51357L16.0472 2.29357L7.84223 10.4936L1.87723 7.50857V7.51357ZM11.8872 17.5236L8.90223 11.5586L17.1072 3.35357L11.8872 17.5236Z" fill="white"/>
        </svg>
          إرسال فحص جديد
        </Link>
      </div>

      <LabFilterBar
        filters={filters}
        workplaces={workplaceNames}
        onChange={(patch) => setFilters((f) => ({ ...f, ...patch }))}
      />

      {loadError ? (
        <div role="alert" className="rounded-xl border border-border-disabled px-5 py-14 text-center text-sm text-secondary">
          <p>{loadError}</p>
          <button
            type="button"
            onClick={retry}
            className="mt-3 cursor-pointer font-semibold text-brand-blue"
          >
            إعادة المحاولة
          </button>
        </div>
      ) : (
        <LabResultsTable rows={rows} loading={loading} onView={(s) => setSelectedId(s.id)} highlightId={highlightRowId} />
      )}

      <SubmissionDetailsModal
        key={selected?.id ?? "none"}
        submission={selected}
        files={details?.files ?? null}
        error={details?.error}
        highlightFileId={openedByLink ? fileParam : null}
        onRetry={retryDetails}
        openingFileId={openingFileId}
        onClose={closeModal}
        onOpenFile={handleOpenFile}
      />

      {activeToast && <Toast {...activeToast} onDone={handleToastDone} />}
    </div>
  );
}
