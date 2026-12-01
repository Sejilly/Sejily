import type { ReactNode } from "react";
import { LabResultsShell } from "@/components/labResults/LabResultsShell";

export default function LabResultsLayout({ children }: { children: ReactNode }) {
    return <LabResultsShell>{children}</LabResultsShell>;
}
