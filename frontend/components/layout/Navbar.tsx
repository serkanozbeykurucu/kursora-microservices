import Link from "next/link";

import { LogoutButton } from "@/components/layout/LogoutButton";
import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { getCurrentUser } from "@/lib/auth/session";
import { cn } from "@/lib/utils";

export async function Navbar() {
  const currentUser = await getCurrentUser();

  return (
    <header className="sticky top-0 z-40 border-b border-border/50 bg-chalk/85 backdrop-blur-md">
      <Container className="flex h-16 items-center justify-between gap-4">
        <Link
          href="/"
          className="font-display text-2xl font-semibold tracking-tight text-ink"
        >
          Kursora
        </Link>

        <nav className="flex items-center gap-2 sm:gap-3">
          <Link
            href="/courses"
            className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
          >
            Courses
          </Link>

          {currentUser ? (
            <>
              <span className="hidden max-w-[11rem] truncate text-sm text-muted-foreground sm:inline">
                {currentUser.fullName}
              </span>
              <LogoutButton />
            </>
          ) : (
            <>
              <Link
                href="/login"
                className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
              >
                Sign in
              </Link>
              <Link
                href="/register"
                className={cn(
                  buttonVariants({ size: "sm" }),
                  "btn-press h-9 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90",
                )}
              >
                Create account
              </Link>
            </>
          )}
        </nav>
      </Container>
    </header>
  );
}
