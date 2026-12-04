import type { ReactNode } from "react";
import { NewTestsShell } from "@/components/newTests/NewTestsShell";
import { NewTestsProvider } from "@/components/newTests/NewTestsContext";
export default function NewTestsLayout({ children }: { children: ReactNode }) {
    return (
        <NewTestsProvider>
            <NewTestsShell>{children}</NewTestsShell>
        </NewTestsProvider>
    );
}
