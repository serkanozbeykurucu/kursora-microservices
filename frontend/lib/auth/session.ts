import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { gatewayFetch } from "@/lib/api/gateway";
import type { User, UserRole } from "@/lib/api/types";
import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_REFRESH_WINDOW_SECONDS,
  REFRESH_TOKEN_COOKIE,
} from "@/lib/auth/constants";

type JwtPayload = {
  exp?: number;
  email?: string;
  unique_name?: string;
  name?: string;
  role?: string | string[];
  full_name?: string;
  sub?: string;
};

function decodeBase64Url(value: string): string {
  const normalized = value.replace(/-/g, "+").replace(/_/g, "/");
  const padded = normalized.padEnd(
    normalized.length + ((4 - (normalized.length % 4)) % 4),
    "=",
  );

  if (typeof atob === "function") {
    return atob(padded);
  }

  return Buffer.from(padded, "base64").toString("utf8");
}

export function decodeJwtPayload(token: string): JwtPayload | null {
  const segments = token.split(".");
  if (segments.length < 2) {
    return null;
  }

  try {
    const json = decodeBase64Url(segments[1]);
    return JSON.parse(json) as JwtPayload;
  } catch {
    return null;
  }
}

export function getTokenSecondsRemaining(token: string): number | null {
  const payload = decodeJwtPayload(token);
  if (!payload?.exp) {
    return null;
  }

  return payload.exp - Math.floor(Date.now() / 1000);
}

export function shouldRefreshAccessToken(token: string): boolean {
  const secondsRemaining = getTokenSecondsRemaining(token);
  if (secondsRemaining === null) {
    return false;
  }

  return secondsRemaining < ACCESS_TOKEN_REFRESH_WINDOW_SECONDS;
}

export async function getAccessToken(): Promise<string | undefined> {
  const cookieStore = await cookies();
  return cookieStore.get(ACCESS_TOKEN_COOKIE)?.value;
}

export async function getRefreshToken(): Promise<string | undefined> {
  const cookieStore = await cookies();
  return cookieStore.get(REFRESH_TOKEN_COOKIE)?.value;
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
