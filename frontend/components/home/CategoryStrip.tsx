import Link from "next/link";

import { Container } from "@/components/layout/Container";
import type { Category } from "@/lib/api/types";

type CategoryStripProps = {
  categories: Category[];
};

export function CategoryStrip({ categories }: CategoryStripProps) {
  if (categories.length === 0) {
    return null;
  }

  return (
    <section className="border-y border-border/70 bg-white/70 py-14 sm:py-16">
      <Container>
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
          Categories
        </h2>
        <ul className="mt-8 flex flex-wrap gap-3">
          {categories.map((category) => (
            <li key={category.id}>
              <Link
                href={`/courses?categoryId=${category.id}`}
                className="lift-card inline-flex rounded-full border border-border bg-card px-5 py-2.5 font-display text-base font-semibold text-ink hover:border-forest/40 hover:bg-mark/40"
              >
                {category.name}
              </Link>
            </li>
          ))}
        </ul>
      </Container>
    </section>
  );
}
