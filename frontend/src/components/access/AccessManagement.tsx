"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { LuPlus } from "react-icons/lu";
import { AccessTable } from "./AccessTable";
import { CreateRequestModal } from "./CreateRequestModal";
import { FilterBar, type Filters } from "./FilterBar";
import { RequestDrawer } from "./RequestDrawer";
import { StatusTabs } from "./StatusTabs";
import { Toast, type ToastData } from "./Toast";
import { normalizeArabic, parseUtc } from "@/features/access/format";
import type { AccessRequest, StatusFilter } from "@/features/access/types";
import { endAccess, getRequest, listRequests } from "@/lib/api/access";
import { ApiError } from "@/lib/api/client";
import { listExtendedRequestIds } from "@/lib/api/notifications";
import { useAutoRefresh } from "@/lib/hooks/useAutoRefresh";
import { ROUTES } from "@/lib/routes";

const EMPTY_FILTERS: Filters = { query: "", sort: "", workplace: "", type: "" };

const NOT_VERIFIED = "حسابك قيد التوثيق. ستتمكن من إدارة طلبات الوصول بعد اكتمال التوثيق.";
const LOAD_FAILED = "تعذر تحميل طلبات الوصول.";

export function AccessManagement() {
  const [requests, setRequests] = useState<AccessRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [tab, setTab] = useState<StatusFilter>("all");
  const [filters, setFilters] = useState<Filters>({ ...EMPTY_FILTERS });
  const [createOpen, setCreateOpen] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [toast, setToast] = useState<ToastData | null>(null);
  const clearToast = useCallback(() => setToast(null), []);
  const [loadError, setLoadError] = useState("");
  const [reloadKey, setReloadKey] = useState(0);
  const [extendedIds, setExtendedIds] = useState<Set<string>>(() => new Set());

  const router = useRouter();
  const params = useSearchParams();
  const requestParam = params.get("request");

  useEffect(() => {
    const ctrl = new AbortController();
    setLoading(true);
    setLoadError("");
    listRequests(ctrl.signal)
      .then((rows) => {
        setRequests(rows);
        setLoading(false);
      })
      .catch((e: unknown) => {
        if (e instanceof DOMException && e.name === "AbortError") return;
        setLoadError(e instanceof ApiError && e.status === 403 ? NOT_VERIFIED : e instanceof ApiError ? e.message : LOAD_FAILED);
        setLoading(false);
      });
    return () => ctrl.abort();
  }, [reloadKey]);

  useEffect(() => {
    let alive = true;
    listExtendedRequestIds()
      .then((ids) => alive && setExtendedIds(ids))
      .catch(() => {});
    return () => {
      alive = false;
    };
  }, [reloadKey]);

  // Silent background refresh: no spinner, keeps already-loaded detail fields of each row.
  const selectedRef = useRef(selectedId);
  useEffect(() => {
    selectedRef.current = selectedId;
  });
  useAutoRefresh(async () => {
    const [rows, ids] = await Promise.all([listRequests(), listExtendedRequestIds().catch(() => null)]);
    setRequests((prev) => {
      const old = new Map(prev.map((x) => [x.id, x]));
      return rows.map((r) => ({ ...old.get(r.id), ...r }));
    });
    if (ids) setExtendedIds(ids);
    setLoadError("");
    const id = selectedRef.current;
    if (id) {
      const full = await getRequest(id).catch(() => null);
      if (full) setRequests((prev) => prev.map((x) => (x.id === full.id ? { ...x, ...full } : x)));
    }
  });

  useEffect(() => {
    if (!selectedId) return;
    let alive = true;
    getRequest(selectedId)
      .then((full) => alive && setRequests((prev) => prev.map((x) => (x.id === full.id ? { ...x, ...full } : x))))
      .catch(() => {});
    return () => {
      alive = false;
    };
  }, [selectedId]);

  const handledParam = useRef<string | null>(null);
  useEffect(() => {
    if (!requestParam) {
      handledParam.current = null;
      return;
    }
    if (loading || loadError || handledParam.current === requestParam) return;
    handledParam.current = requestParam; // handle each deep link once, so closing the drawer can't re-open it
    if (requests.some((r) => r.id === requestParam)) setSelectedId(requestParam);
    else {
      setToast({ message: "هذا الطلب غير متاح حالياً", tone: "error" });
      router.replace(ROUTES.access);
    }
  }, [requestParam, loading, loadError, requests, router]);

  const workplaceNames = useMemo(() => [...new Set(requests.map((r) => r.workplace))], [requests]);

  const counts = useMemo(() => {
    const c: Record<StatusFilter, number> = { all: requests.length, active: 0, pending: 0, expired: 0, rejected: 0 };
    for (const r of requests) c[r.status]++;
    return c;
  }, [requests]);

  const rows = useMemo(() => {
    const q = normalizeArabic(filters.query);
    const out = requests.filter(
      (r) =>
        (tab === "all" || r.status === tab) &&
        (!filters.workplace || r.workplace === filters.workplace) &&
        (!filters.type || r.type === filters.type) &&
        (!q || normalizeArabic(r.patientName).includes(q)),
    );
    
    const time = (r: AccessRequest) => parseUtc(r.requestedAt).getTime();
    out.sort((a, b) => (filters.sort === "oldest" ? time(a) - time(b) : time(b) - time(a)));
    return out;
  }, [requests, tab, filters]);

  const found = requests.find((r) => r.id === selectedId) ?? null;
  const selected = found && { ...found, extendedByPatient: found.extendedByPatient || extendedIds.has(found.id) };

  const handleCreated = useCallback((r: AccessRequest | null) => {
    if (r) setRequests((prev) => [r, ...prev]);
    if (!r || r.type === "emergency") setReloadKey((k) => k + 1);
    setTab("all");
    setFilters({ ...EMPTY_FILTERS });
    setToast({ message: "تم إرسال طلب الوصول بنجاح", tone: "success" });
  }, []);

  const closeDrawer = useCallback(() => {
    setSelectedId(null);
    if (requestParam) router.replace(ROUTES.access);
  }, [requestParam, router]);

  const handleEnd = useCallback(
    async (r: AccessRequest) => {
      const res = await endAccess(r.id);
      if (res.ok) {
        if (res.request) setRequests((prev) => prev.map((x) => (x.id === r.id ? res.request! : x)));
        else setReloadKey((k) => k + 1);
        setToast({ message: "تم إنهاء الوصول مع المريض", tone: "success" });
      } else if (res.reason === "not_active") {
        setReloadKey((k) => k + 1);
        setToast({ message: "هذا الوصول لم يعد نشطاً", tone: "error" });
      } else {
        setToast({ message: "تعذر إنهاء الوصول. يرجى المحاولة مرة أخرى.", tone: "error" });
      }
      closeDrawer();
    },
    [closeDrawer],
  );

  return (
    <div className="mx-auto flex w-full max-w-360 flex-col gap-10">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-2">
          <h1 className="text-2xl font-bold text-ink">إدارة الوصول</h1>
          <p className="text-base font-normal text-secondary">متابعة حالة طلباتك وإرسال طلبات وصول جديدة للمرضى</p>
        </div>
        <button
          type="button"
          onClick={() => setCreateOpen(true)}
          className="inline-flex h-12 cursor-pointer items-center gap-2.5 rounded-xl bg-brand-green px-4 text-base font-semibold text-white transition-colors hover:bg-brand-green-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-green"
        >
          <LuPlus className="size-5" />
          إنشاء طلب وصول جديد
        </button>
      </div>

      <div className="flex flex-col gap-8">
      <StatusTabs value={tab} counts={counts} onChange={setTab} />

      <div className="flex flex-col gap-5">
      <FilterBar
        filters={filters}
        workplaces={workplaceNames}
        onChange={(patch) => setFilters((f) => ({ ...f, ...patch }))}
      />

      {loadError ? (
        <div role="alert" className="rounded-xl border border-border-disabled px-5 py-14 text-center text-sm text-secondary">
          <p>{loadError}</p>
          {loadError !== NOT_VERIFIED && (
            <button type="button" onClick={() => setReloadKey((k) => k + 1)} className="mt-3 cursor-pointer font-semibold text-brand-blue">
              إعادة المحاولة
            </button>
          )}
        </div>
      ) : (
        <AccessTable rows={rows} loading={loading} onView={(r) => setSelectedId(r.id)} />
      )}
      </div>
      </div>

      <CreateRequestModal open={createOpen} onClose={() => setCreateOpen(false)} onCreated={handleCreated} />

      <RequestDrawer
        key={selectedId ?? "none"}
        request={selected}
        onClose={closeDrawer}
        onViewRecord={() => setToast({ message: "عرض السجل الطبي سيتاح في المرحلة القادمة", tone: "info" })}
        onEnd={handleEnd}
      />

      {toast && <Toast {...toast} onDone={clearToast} />}
    </div>
  );
}
