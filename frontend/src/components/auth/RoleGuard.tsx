"use client";

import { useEffect, useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { ENFORCE_ROLE_GUARD, getDoctorKind, homeRouteFor, type DoctorKind } from "@/lib/auth/role";

/** يسمح بالصفحة لنوع الطبيب المحدد فقط، وغير كده يحوّله لصفحته الرئيسية. */
export function RoleGuard({ allow, children }: { allow: DoctorKind; children: ReactNode }) {
  const router = useRouter();
  const [ok, setOk] = useState(!ENFORCE_ROLE_GUARD);

  useEffect(() => {
    if (!ENFORCE_ROLE_GUARD) return;
    const kind = getDoctorKind();
    if (kind === allow) setOk(true);
    else router.replace(homeRouteFor(kind));
  }, [allow, router]);

  return ok ? <>{children}</> : null;
}
