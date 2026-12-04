import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { gatewayFetch } from "@/lib/api/gateway";
import type { User, UserRole } from "@/lib/api/types";
import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_EXPIRES_AT_COOKIE,
  REFRESH_TOKEN_COOKIE,
} from "@/lib/auth/constants";

export { shouldRefreshAccessToken } from "@/lib/auth/cookie-headers";

export async function getAccessToken(): Promise<string | undefined> {
  const cookieStore = await cookies();
  return cookieStore.get(ACCESS_TOKEN_COOKIE)?.value;
}

export async function getRefreshToken(): Promise<string | undefined> {
  const cookieStore = await cookies();
  return cookieStore.get(REFRESH_TOKEN_COOKIE)?.value;
}

export async function getAccessTokenExpiresAt(): Promise<string | undefined> {
  const cookieStore = await cookies();
  return cookieStore.get(ACCESS_TOKEN_EXPIRES_AT_COOKIE)?.value;
}

export async function getCurrentUser(): Promise<User | null> {
  const accessToken = await getAccessToken();
  if (!accessToken) {
    return null;
  }

  try {
    return await gatewayFetch<User>("/identity/api/v1/users/me", {
      cache: "no-store",
    });
  } catch {
    return null;
  }
}

export async function requireRole(role: UserRole): Promise<User> {
  const currentUser = await getCurrentUser();
  if (!currentUser || currentUser.role !== role) {
    redirect("/");
  }

  return currentUser;
}

export { isProtectedPath } from "@/lib/auth/cookie-headers";
