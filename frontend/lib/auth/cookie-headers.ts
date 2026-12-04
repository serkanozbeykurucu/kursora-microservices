import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_EXPIRES_AT_COOKIE,
  ACCESS_TOKEN_REFRESH_WINDOW_SECONDS,
  ACCESS_TOKEN_TTL_SECONDS,
  REFRESH_TOKEN_COOKIE,
  REFRESH_TOKEN_TTL_SECONDS,
} from "@/lib/auth/constants";

function cookieSecureFlag(): boolean {
  return process.env.NODE_ENV === "production";
}

export function resolveAccessTokenExpiresAt(
  expiresInSeconds?: number,
): number {
  const accessMaxAge = expiresInSeconds ?? ACCESS_TOKEN_TTL_SECONDS;
  return Math.floor(Date.now() / 1000) + accessMaxAge;
}

export function shouldRefreshAccessToken(
  accessToken: string | undefined,
  expiresAtRaw: string | undefined,
): boolean {
  if (!accessToken) {
    return true;
  }

  if (!expiresAtRaw) {
    return false;
  }

  const expiresAt = Number.parseInt(expiresAtRaw, 10);
  if (Number.isNaN(expiresAt)) {
    return false;
  }

  const secondsRemaining = expiresAt - Math.floor(Date.now() / 1000);
  return secondsRemaining < ACCESS_TOKEN_REFRESH_WINDOW_SECONDS;
}

export function buildAuthCookieHeaders(
  accessToken: string,
  refreshToken: string,
  expiresInSeconds?: number,
): string[] {
  const secure = cookieSecureFlag() ? "; Secure" : "";
  const accessMaxAge = expiresInSeconds ?? ACCESS_TOKEN_TTL_SECONDS;
  const expiresAt = resolveAccessTokenExpiresAt(expiresInSeconds);

  return [
    `${ACCESS_TOKEN_COOKIE}=${accessToken}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${accessMaxAge}${secure}`,
    `${REFRESH_TOKEN_COOKIE}=${refreshToken}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${REFRESH_TOKEN_TTL_SECONDS}${secure}`,
    `${ACCESS_TOKEN_EXPIRES_AT_COOKIE}=${expiresAt}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${accessMaxAge}${secure}`,
  ];
}

export function buildClearAuthCookieHeaders(): string[] {
  const secure = cookieSecureFlag() ? "; Secure" : "";

  return [
    `${ACCESS_TOKEN_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${secure}`,
    `${REFRESH_TOKEN_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${secure}`,
    `${ACCESS_TOKEN_EXPIRES_AT_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${secure}`,
  ];
}

export function isProtectedPath(pathname: string): boolean {
  return (
    pathname.startsWith("/cart") ||
    pathname.startsWith("/checkout") ||
    pathname.startsWith("/orders") ||
    pathname.startsWith("/my-courses") ||
    pathname.startsWith("/notifications") ||
    pathname.startsWith("/instructor") ||
    pathname.startsWith("/admin")
  );
}
