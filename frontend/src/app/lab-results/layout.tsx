import type { ReactNode } from "react";
import { LabResultsShell } from "@/components/labResults/LabResultsShell";
import { RoleGuard } from "@/components/auth/RoleGuard";

export default function LabResultsLayout({ children }: { children: ReactNode }) {
    return (
        <RoleGuard allow="examCenter">
            <LabResultsShell>{children}</LabResultsShell>
        </RoleGuard>
    );
}
