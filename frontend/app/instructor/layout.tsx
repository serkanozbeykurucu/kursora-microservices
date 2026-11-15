import type { ReactNode } from "react";

import { requireRole } from "@/lib/auth/session";

type InstructorLayoutProps = {
  children: ReactNode;
};

export default async function InstructorLayout({
  children,
}: InstructorLayoutProps) {
  await requireRole("Instructor");

  return children;
}
