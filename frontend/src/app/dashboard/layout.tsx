import type { ReactNode } from "react";
import { DashboardShell } from "@/components/dashboard/DashboardShell";
import { RoleGuard } from "@/components/auth/RoleGuard";

export default function DashboardLayout({ children }: { children: ReactNode }) {
  return (
    <RoleGuard allow="general">
      <DashboardShell>{children}</DashboardShell>
    </RoleGuard>
  );
}
