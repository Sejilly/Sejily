"use client";

import { useEffect, useRef } from "react";
export const DATA_CHANGED_EVENT = "sejily:data-changed";

const MIN_GAP_MS = 3_000;

export function useAutoRefresh(refresh: () => void | Promise<unknown>, intervalMs = 30_000) {
    const fn = useRef(refresh);
    useEffect(() => {
        fn.current = refresh;
    });

    useEffect(() => {
        let last = Date.now();
        const run = () => {
        if (document.hidden) return;
        const now = Date.now();
        if (now - last < MIN_GAP_MS) return;
        last = now;
        void Promise.resolve(fn.current()).catch(() => {});
        };

        const id = window.setInterval(run, intervalMs);
        document.addEventListener("visibilitychange", run);
        window.addEventListener("focus", run);
        window.addEventListener("pageshow", run);
        window.addEventListener(DATA_CHANGED_EVENT, run);
        return () => {
        window.clearInterval(id);
        document.removeEventListener("visibilitychange", run);
        window.removeEventListener("focus", run);
        window.removeEventListener("pageshow", run);
        window.removeEventListener(DATA_CHANGED_EVENT, run);
        };
    }, [intervalMs]);
}
