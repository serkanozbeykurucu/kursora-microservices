import Link from "next/link";

import { CategoryForm } from "@/components/admin/CategoryForm";
import { Container } from "@/components/layout/Container";
import { getManagedCategories } from "@/lib/api/catalog";

export default async function AdminCategoriesPage() {
  const categories = await getManagedCategories();

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <div className="flex flex-wrap gap-3 text-sm">
          <Link
            href="/admin/users"
            className="font-medium text-muted-foreground transition-colors hover:text-ink"
          >
            Users
          </Link>
          <Link
            href="/admin/categories"
            className="font-medium text-ink underline-offset-4 hover:underline"
          >
            Categories
          </Link>
        </div>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Categories
        </h1>
        <p className="text-muted-foreground">
          Create, rename, or delete course categories.
        </p>
      </div>

      <div className="rounded-2xl border border-border/70 bg-card/50 px-5 sm:px-6">
        <CategoryForm />
        {categories.map((category) => (
          <CategoryForm key={category.id} category={category} />
        ))}
      </div>
    </Container>
  );
}
