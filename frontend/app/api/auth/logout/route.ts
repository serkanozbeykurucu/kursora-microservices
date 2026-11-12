import { NextResponse } from "next/server";

import { logoutSession } from "@/lib/api/identity";
import { clearAuthCookies } from "@/lib/auth/cookies";

export async function POST(): Promise<NextResponse> {
  try {
    await logoutSession();
  } catch {
    // Best-effort: always clear local cookies even if Identity is unreachable.
  }

  await clearAuthCookies();
  return NextResponse.json({ message: "Signed out." });
}
