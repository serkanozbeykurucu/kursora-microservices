import { NextResponse, type NextRequest } from "next/server";

import {
  ACCESS_TOKEN_COOKIE,
  ACCESS_TOKEN_EXPIRES_AT_COOKIE,
  REFRESH_TOKEN_COOKIE,
} from "@/lib/auth/constants";
import {
  buildAuthCookieHeaders,
  buildClearAuthCookieHeaders,
  isProtectedPath,
  resolveAccessTokenExpiresAt,
  shouldRefreshAccessToken,
} from "@/lib/auth/cookie-headers";

type IdentityTokenResponse = {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
};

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

function buildRequestCookieHeader(
  request: NextRequest,
  overrides: Record<string, string | null>,
): string {
  const cookieJar = new Map<string, string>();

  for (const cookie of request.cookies.getAll()) {
    cookieJar.set(cookie.name, cookie.value);
  }

  for (const [cookieName, cookieValue] of Object.entries(overrides)) {
    if (cookieValue === null) {
      cookieJar.delete(cookieName);
    } else {
      cookieJar.set(cookieName, cookieValue);
    }
  }

  return Array.from(cookieJar.entries())
    .map(([cookieName, cookieValue]) => `${cookieName}=${cookieValue}`)
    .join("; ");
}

function createPassthroughResponse(
  request: NextRequest,
  cookieOverrides?: Record<string, string | null>,
): NextResponse {
  if (!cookieOverrides) {
    return NextResponse.next();
  }

  const requestHeaders = new Headers(request.headers);
  requestHeaders.set("cookie", buildRequestCookieHeader(request, cookieOverrides));

  return NextResponse.next({
    request: {
      headers: requestHeaders,
    },
  });
}

export async function middleware(request: NextRequest): Promise<NextResponse> {
  const { pathname, search } = request.nextUrl;
  const accessToken = request.cookies.get(ACCESS_TOKEN_COOKIE)?.value;
  const refreshToken = request.cookies.get(REFRESH_TOKEN_COOKIE)?.value;
  const accessTokenExpiresAt = request.cookies.get(
    ACCESS_TOKEN_EXPIRES_AT_COOKIE,
  )?.value;
  const requiresAuth = isProtectedPath(pathname);

  let effectiveAccessToken = accessToken;
  let response = createPassthroughResponse(request);

  const needsRefresh =
    Boolean(refreshToken) &&
    shouldRefreshAccessToken(accessToken, accessTokenExpiresAt);

  if (needsRefresh && refreshToken) {
    const tokens = await refreshSession(refreshToken);
    if (tokens) {
      const expiresAt = resolveAccessTokenExpiresAt(tokens.expiresIn);
      response = createPassthroughResponse(request, {
        [ACCESS_TOKEN_COOKIE]: tokens.accessToken,
        [REFRESH_TOKEN_COOKIE]: tokens.refreshToken,
        [ACCESS_TOKEN_EXPIRES_AT_COOKIE]: String(expiresAt),
      });
      applySetCookies(
        response,
        buildAuthCookieHeaders(
          tokens.accessToken,
          tokens.refreshToken,
          tokens.expiresIn,
        ),
      );
      effectiveAccessToken = tokens.accessToken;
    } else if (!accessToken) {
      response = createPassthroughResponse(request, {
        [ACCESS_TOKEN_COOKIE]: null,
        [REFRESH_TOKEN_COOKIE]: null,
        [ACCESS_TOKEN_EXPIRES_AT_COOKIE]: null,
      });
      applySetCookies(response, buildClearAuthCookieHeaders());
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

  return response;
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp)$).*)",
  ],
};
