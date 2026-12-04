import { cookies } from "next/headers";

import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_EXPIRES_AT_COOKIE,
  ACCESS_TOKEN_TTL_SECONDS,
  REFRESH_TOKEN_COOKIE,
  REFRESH_TOKEN_TTL_SECONDS,
} from "@/lib/auth/constants";
import { resolveAccessTokenExpiresAt } from "@/lib/auth/cookie-headers";

function cookieSecureFlag(): boolean {
  return process.env.NODE_ENV === "production";
}

export async function setAuthCookies(
  accessToken: string,
  refreshToken: string,
  expiresInSeconds?: number,
): Promise<void> {
  const cookieStore = await cookies();
  const secure = cookieSecureFlag();
  const accessMaxAge = expiresInSeconds ?? ACCESS_TOKEN_TTL_SECONDS;
  const expiresAt = resolveAccessTokenExpiresAt(expiresInSeconds);

  cookieStore.set(ACCESS_TOKEN_COOKIE, accessToken, {
    httpOnly: true,
    sameSite: "lax",
    secure,
    path: "/",
    maxAge: accessMaxAge,
  });

  cookieStore.set(REFRESH_TOKEN_COOKIE, refreshToken, {
    httpOnly: true,
    sameSite: "lax",
    secure,
    path: "/",
    maxAge: REFRESH_TOKEN_TTL_SECONDS,
  });

  cookieStore.set(ACCESS_TOKEN_EXPIRES_AT_COOKIE, String(expiresAt), {
    httpOnly: true,
    sameSite: "lax",
    secure,
    path: "/",
    maxAge: accessMaxAge,
  });
}

export async function clearAuthCookies(): Promise<void> {
  const cookieStore = await cookies();
  cookieStore.delete(ACCESS_TOKEN_COOKIE);
  cookieStore.delete(REFRESH_TOKEN_COOKIE);
  cookieStore.delete(ACCESS_TOKEN_EXPIRES_AT_COOKIE);
}
