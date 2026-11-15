import type { ReactNode } from "react";

import { requireRole } from "@/lib/auth/session";

type AdminLayoutProps = {
  children: ReactNode;
};

export default async function AdminLayout({ children }: AdminLayoutProps) {
  await requireRole("Admin");

  return children;
}
