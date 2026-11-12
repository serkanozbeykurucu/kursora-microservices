import { NextResponse } from "next/server";

import { ApiError, getDisplayErrorMessage } from "@/lib/api/errors";
import { refreshTokens } from "@/lib/api/identity";
import { clearAuthCookies, setAuthCookies } from "@/lib/auth/cookies";
import { getRefreshToken } from "@/lib/auth/session";

export async function POST(): Promise<NextResponse> {
  const refreshToken = await getRefreshToken();
  if (!refreshToken) {
    await clearAuthCookies();
    return NextResponse.json(
      { message: "No refresh token." },
      { status: 401 },
    );
  }

  try {
    const tokens = await refreshTokens(refreshToken);
    await setAuthCookies(
      tokens.accessToken,
      tokens.refreshToken,
      tokens.expiresIn,
    );
    return NextResponse.json({ message: "Token refreshed." });
  } catch (error) {
    await clearAuthCookies();

    if (error instanceof ApiError) {
      return NextResponse.json(
        { message: getDisplayErrorMessage(error) },
        { status: error.responseCode },
      );
    }

    return NextResponse.json(
      { message: "Unable to refresh the session." },
      { status: 500 },
    );
  }
}
