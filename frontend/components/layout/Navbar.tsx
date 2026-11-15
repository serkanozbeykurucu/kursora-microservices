import Link from "next/link";

import { LogoutButton } from "@/components/layout/LogoutButton";
import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { getUnreadNotificationCount } from "@/lib/api/notifications";
import { getCart } from "@/lib/api/ordering";
import { getCurrentUser } from "@/lib/auth/session";
import { cn } from "@/lib/utils";

export async function Navbar() {
  const currentUser = await getCurrentUser();

  let cartItemCount = 0;
  let unreadCount = 0;

  if (currentUser) {
    const [cartResult, unreadResult] = await Promise.allSettled([
      getCart(),
      getUnreadNotificationCount(),
    ]);

    if (cartResult.status === "fulfilled") {
      cartItemCount = cartResult.value.items.length;
    }

    if (unreadResult.status === "fulfilled") {
      unreadCount = unreadResult.value.count;
    }
  }

  return (
    <header className="sticky top-0 z-40 border-b border-border/50 bg-chalk/85 backdrop-blur-md">
      <Container className="flex h-16 items-center justify-between gap-4">
        <Link
          href="/"
          className="font-display text-2xl font-semibold tracking-tight text-ink"
        >
          Kursora
        </Link>

        <nav className="flex flex-wrap items-center justify-end gap-x-3 gap-y-2">
          <Link
            href="/courses"
            className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
          >
            Courses
          </Link>

          {currentUser ? (
            <>
              {currentUser.role === "Instructor" ? (
                <Link
                  href="/instructor"
                  className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
                >
                  Instructor
                </Link>
              ) : null}
              {currentUser.role === "Admin" ? (
                <>
                  <Link
                    href="/admin/users"
                    className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
                  >
                    Users
                  </Link>
                  <Link
                    href="/admin/categories"
                    className="hidden text-sm font-medium text-muted-foreground transition-colors hover:text-ink sm:inline"
                  >
                    Categories
                  </Link>
                </>
              ) : null}
              <Link
                href="/my-courses"
                className="hidden text-sm font-medium text-muted-foreground transition-colors hover:text-ink sm:inline"
              >
                My courses
              </Link>
              <Link
                href="/orders"
                className="hidden text-sm font-medium text-muted-foreground transition-colors hover:text-ink md:inline"
              >
                Orders
              </Link>
              <Link
                href="/cart"
                className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
              >
                Cart
                {cartItemCount > 0 ? (
                  <span className="ml-1 inline-flex min-w-5 items-center justify-center rounded-full bg-forest px-1.5 text-[0.7rem] font-semibold text-chalk">
                    {cartItemCount}
                  </span>
                ) : null}
              </Link>
              <Link
                href="/notifications"
                className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
              >
                Alerts
                {unreadCount > 0 ? (
                  <span className="ml-1 inline-flex min-w-5 items-center justify-center rounded-full bg-star px-1.5 text-[0.7rem] font-semibold text-ink">
                    {unreadCount > 99 ? "99+" : unreadCount}
                  </span>
                ) : null}
              </Link>
              <span className="hidden max-w-[9rem] truncate text-sm text-muted-foreground xl:inline">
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
