import { Suspense } from "react";
import type { Metadata } from "next";
import { LabResultsHistory } from "@/components/labResults/LabResultsHistory";
import { FlashToast } from "@/components/labResults/FlashToast";

export const metadata: Metadata = { title: "سجل الفحوصات | سجلّي" };

export default function LabResultsPage() {
    return (
        <Suspense fallback={null}>
        <LabResultsHistory />
        <FlashToast />
        </Suspense>
  );
}
