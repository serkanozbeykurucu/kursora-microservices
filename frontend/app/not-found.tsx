import Link from "next/link";

import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export default function NotFoundPage() {
  return (
    <Container className="py-24 text-center">
      <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
        Page not found
      </h1>
      <p className="mx-auto mt-4 max-w-md text-muted-foreground">
        That page does not exist or the course was removed.
      </p>
      <Link
        href="/courses"
        className={cn(
          buttonVariants({ size: "lg" }),
          "btn-press mt-8 inline-flex h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
        )}
      >
        Browse courses
      </Link>
    </Container>
  );
}
