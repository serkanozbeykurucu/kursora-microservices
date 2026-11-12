import { Suspense } from "react";

import { LoginForm } from "@/components/auth/LoginForm";
import { Container } from "@/components/layout/Container";

export const metadata = {
  title: "Sign in",
};

export default function LoginPage() {
  return (
    <Container className="flex justify-center py-16 sm:py-24">
      <div className="w-full max-w-md space-y-6 rounded-2xl border border-border bg-card p-7 shadow-[0_18px_40px_-28px_rgba(18,20,18,0.45)] sm:p-9">
        <div className="space-y-2">
          <h1 className="font-display text-3xl font-semibold tracking-tight text-ink">
            Sign in
          </h1>
          <p className="text-sm text-muted-foreground">
            Use your Kursora account to continue.
          </p>
        </div>
        <Suspense
          fallback={<div className="h-40 animate-pulse rounded-xl bg-muted" />}
        >
          <LoginForm />
        </Suspense>
      </div>
    </Container>
  );
}
