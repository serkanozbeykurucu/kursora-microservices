import { Suspense } from "react";
import Link from "next/link";

import { UserEditForm } from "@/components/admin/UserEditForm";
import { UserFilters } from "@/components/admin/UserFilters";
import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { getUsers } from "@/lib/api/identity";

type AdminUsersPageProps = {
  searchParams: Promise<{
    search?: string;
    role?: string;
    pageNumber?: string;
  }>;
};

export default async function AdminUsersPage({
  searchParams,
}: AdminUsersPageProps) {
  const params = await searchParams;
  const pageNumber = Math.max(1, Number(params.pageNumber ?? "1") || 1);
  const search = params.search?.trim() || undefined;
  const role = params.role?.trim() || undefined;

  const usersPage = await getUsers({
    search,
    role,
    pageNumber,
    pageSize: 20,
  });

  function buildHref(nextPage: number): string {
    const nextParams = new URLSearchParams();
    if (search) {
      nextParams.set("search", search);
    }
    if (role) {
      nextParams.set("role", role);
    }
    if (nextPage > 1) {
      nextParams.set("pageNumber", String(nextPage));
    }
    const query = nextParams.toString();
    return query ? `/admin/users?${query}` : "/admin/users";
  }

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <div className="flex flex-wrap gap-3 text-sm">
          <Link
            href="/admin/users"
            className="font-medium text-ink underline-offset-4 hover:underline"
          >
            Users
          </Link>
          <Link
            href="/admin/categories"
            className="font-medium text-muted-foreground transition-colors hover:text-ink"
          >
            Categories
          </Link>
        </div>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Users
        </h1>
        <p className="text-muted-foreground">
          Update names and roles, or soft-delete accounts. New users register
          via the public form.
        </p>
      </div>

      <Suspense fallback={null}>
        <UserFilters />
      </Suspense>

      {usersPage.items.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">No users matched these filters.</p>
        </div>
      ) : (
        <>
          <ul className="rounded-2xl border border-border/70 bg-card/50 px-5 sm:px-6">
            {usersPage.items.map((user) => (
              <UserEditForm key={user.id} user={user} />
            ))}
          </ul>
          <Pagination
            pageNumber={usersPage.pageNumber}
            totalPages={usersPage.totalPages}
            hasPreviousPage={usersPage.hasPreviousPage}
            hasNextPage={usersPage.hasNextPage}
            buildHref={buildHref}
          />
        </>
      )}
    </Container>
  );
}
