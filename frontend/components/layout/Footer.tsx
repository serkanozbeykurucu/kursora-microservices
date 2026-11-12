import Link from "next/link";

import { Container } from "@/components/layout/Container";

export function Footer() {
  return (
    <footer className="mt-auto border-t border-border/70 bg-white">
      <Container className="flex flex-col gap-4 py-10 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-1">
          <p className="font-display text-xl font-semibold text-ink">Kursora</p>
          <p className="max-w-sm text-sm text-muted-foreground">
            Online courses for students and instructors. Prices in PLN.
          </p>
        </div>
        <nav className="flex flex-wrap gap-x-6 gap-y-2 text-sm">
          <Link href="/courses" className="text-forest underline-offset-4 hover:underline">
            Browse courses
          </Link>
          <Link href="/login" className="text-muted-foreground hover:text-ink">
            Sign in
          </Link>
          <Link href="/register" className="text-muted-foreground hover:text-ink">
            Create account
          </Link>
        </nav>
      </Container>
    </footer>
  );
}
