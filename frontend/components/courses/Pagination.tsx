import Link from "next/link";

import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/utils";

type PaginationProps = {
  pageNumber: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
  buildHref: (pageNumber: number) => string;
};

export function Pagination({
  pageNumber,
  totalPages,
  hasPreviousPage,
  hasNextPage,
  buildHref,
}: PaginationProps) {
  if (totalPages <= 1) {
    return null;
  }

  return (
    <nav
      aria-label="Pagination"
      className="mt-10 flex items-center justify-between gap-4"
    >
      {hasPreviousPage ? (
        <Link
          href={buildHref(pageNumber - 1)}
          className={cn(
            buttonVariants({ variant: "outline", size: "sm" }),
            "btn-press h-9 rounded-full px-4",
          )}
        >
          Previous
        </Link>
      ) : (
        <span
          className={cn(
            buttonVariants({ variant: "outline", size: "sm" }),
            "pointer-events-none h-9 rounded-full px-4 opacity-40",
          )}
        >
          Previous
        </span>
      )}

      <p className="text-sm text-muted-foreground">
        Page {pageNumber} of {totalPages}
      </p>

      {hasNextPage ? (
        <Link
          href={buildHref(pageNumber + 1)}
          className={cn(
            buttonVariants({ variant: "outline", size: "sm" }),
            "btn-press h-9 rounded-full px-4",
          )}
        >
          Next
        </Link>
      ) : (
        <span
          className={cn(
            buttonVariants({ variant: "outline", size: "sm" }),
            "pointer-events-none h-9 rounded-full px-4 opacity-40",
          )}
        >
          Next
        </span>
      )}
    </nav>
  );
}
