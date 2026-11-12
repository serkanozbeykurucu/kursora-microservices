import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_TTL_SECONDS,
  REFRESH_TOKEN_COOKIE,
  REFRESH_TOKEN_TTL_SECONDS,
} from "@/lib/auth/constants";

function cookieSecureFlag(): boolean {
  return process.env.NODE_ENV === "production";
}

export function buildAuthCookieHeaders(
  accessToken: string,
  refreshToken: string,
  expiresInSeconds?: number,
): string[] {
  const secure = cookieSecureFlag() ? "; Secure" : "";
  const accessMaxAge = expiresInSeconds ?? ACCESS_TOKEN_TTL_SECONDS;

  return [
    `${ACCESS_TOKEN_COOKIE}=${accessToken}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${accessMaxAge}${secure}`,
    `${REFRESH_TOKEN_COOKIE}=${refreshToken}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${REFRESH_TOKEN_TTL_SECONDS}${secure}`,
  ];
}

export function buildClearAuthCookieHeaders(): string[] {
  const secure = cookieSecureFlag() ? "; Secure" : "";

  return [
    `${ACCESS_TOKEN_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${secure}`,
    `${REFRESH_TOKEN_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${secure}`,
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
