import { NextResponse, type NextRequest } from "next/server";

import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_REFRESH_WINDOW_SECONDS,
  REFRESH_TOKEN_COOKIE,
} from "@/lib/auth/constants";
import {
  buildAuthCookieHeaders,
  buildClearAuthCookieHeaders,
  isProtectedPath,
} from "@/lib/auth/cookie-headers";

type JwtPayload = {
  exp?: number;
};

type IdentityTokenResponse = {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
};

function decodeJwtPayload(token: string): JwtPayload | null {
  const segments = token.split(".");
  if (segments.length < 2) {
    return null;
  }

  try {
    const normalized = segments[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = normalized.padEnd(
      normalized.length + ((4 - (normalized.length % 4)) % 4),
      "=",
    );
    const json = atob(padded);
    return JSON.parse(json) as JwtPayload;
  } catch {
    return null;
  }
}

function shouldRefreshAccessToken(token: string): boolean {
  const payload = decodeJwtPayload(token);
  if (!payload?.exp) {
    return false;
  }

  const secondsRemaining = payload.exp - Math.floor(Date.now() / 1000);
  return secondsRemaining < ACCESS_TOKEN_REFRESH_WINDOW_SECONDS;
}

function getGatewayBaseUrl(): string {
  return process.env.GATEWAY_URL ?? "http://localhost:5000";
}

async function refreshSession(
  refreshToken: string,
): Promise<IdentityTokenResponse | null> {
  try {
    const response = await fetch(
      `${getGatewayBaseUrl()}/identity/api/v1/auth/refresh`,
      {
        method: "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ refreshToken }),
        cache: "no-store",
      },
    );

    if (!response.ok) {
      return null;
    }

    return (await response.json()) as IdentityTokenResponse;
  } catch {
    return null;
  }
}

function applySetCookies(
  response: NextResponse,
  setCookieHeaders: string[],
): void {
  for (const header of setCookieHeaders) {
    response.headers.append("Set-Cookie", header);
  }
}

export async function middleware(request: NextRequest): Promise<NextResponse> {
  const { pathname, search } = request.nextUrl;
  const accessToken = request.cookies.get(ACCESS_TOKEN_COOKIE)?.value;
  const refreshToken = request.cookies.get(REFRESH_TOKEN_COOKIE)?.value;
  const requiresAuth = isProtectedPath(pathname);

  const nextResponse = NextResponse.next();
  let effectiveAccessToken = accessToken;

  const needsRefresh =
    Boolean(refreshToken) &&
    (!accessToken || shouldRefreshAccessToken(accessToken));

  if (needsRefresh && refreshToken) {
    const tokens = await refreshSession(refreshToken);
    if (tokens) {
      applySetCookies(
        nextResponse,
        buildAuthCookieHeaders(
          tokens.accessToken,
          tokens.refreshToken,
          tokens.expiresIn,
        ),
      );
      effectiveAccessToken = tokens.accessToken;
    } else if (!accessToken) {
      applySetCookies(nextResponse, buildClearAuthCookieHeaders());
      effectiveAccessToken = undefined;
    }
  }

  if (requiresAuth && !effectiveAccessToken) {
    const loginUrl = request.nextUrl.clone();
    loginUrl.pathname = "/login";
    loginUrl.search = "";
    loginUrl.searchParams.set("returnUrl", `${pathname}${search}`);

    const redirectResponse = NextResponse.redirect(loginUrl);
    if (needsRefresh && !effectiveAccessToken) {
      applySetCookies(redirectResponse, buildClearAuthCookieHeaders());
    }

    return redirectResponse;
  }

  return nextResponse;
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp)$).*)",
  ],
};
