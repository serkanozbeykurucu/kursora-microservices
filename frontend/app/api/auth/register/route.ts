import { NextResponse } from "next/server";

import { ApiError, getDisplayErrorMessage } from "@/lib/api/errors";
import { loginWithPassword, registerAccount } from "@/lib/api/identity";
import { setAuthCookies } from "@/lib/auth/cookies";
import { registerSchema } from "@/lib/validation/auth";

export async function POST(request: Request): Promise<NextResponse> {
  let body: unknown;

  try {
    body = await request.json();
  } catch {
    return NextResponse.json(
      { message: "Invalid request body." },
      { status: 400 },
    );
  }

  const parsed = registerSchema.safeParse(body);
  if (!parsed.success) {
    const message = parsed.error.issues.map((issue) => issue.message).join("; ");
    return NextResponse.json({ message }, { status: 400 });
  }

  try {
    await registerAccount(parsed.data);
    const tokens = await loginWithPassword({
      email: parsed.data.email,
      password: parsed.data.password,
    });
    await setAuthCookies(
      tokens.accessToken,
      tokens.refreshToken,
      tokens.expiresIn,
    );

    return NextResponse.json({ message: "Account created." }, { status: 201 });
  } catch (error) {
    if (error instanceof ApiError) {
      return NextResponse.json(
        { message: getDisplayErrorMessage(error) },
        { status: error.responseCode },
      );
    }

    return NextResponse.json(
      { message: "Unable to create an account right now." },
      { status: 500 },
    );
  }
}
