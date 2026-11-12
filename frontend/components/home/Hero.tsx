import Link from "next/link";

import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export function Hero() {
  return (
    <section className="hero-notebook relative isolate overflow-hidden">
      <Container className="relative flex min-h-[min(88vh,52rem)] flex-col justify-center py-16 sm:py-20">
        <div className="max-w-3xl">
          <p className="font-display text-[clamp(3.25rem,12vw,7.5rem)] font-semibold leading-[0.9] tracking-tight text-ink">
            <span className="relative inline-block">
              Kursora
              <span
                aria-hidden="true"
                className="animate-mark-sweep absolute -inset-x-1 bottom-[0.12em] -z-10 h-[0.28em] rounded-sm bg-mark"
              />
            </span>
          </p>

          <p className="mt-8 max-w-xl text-xl leading-relaxed text-muted-foreground sm:text-2xl">
            Courses with clear paths, honest ratings, and prices in PLN.
          </p>

          <div className="mt-10">
            <Link
              href="/courses"
              className={cn(
                buttonVariants({ size: "lg" }),
                "btn-press h-12 rounded-full bg-forest px-7 text-base text-chalk hover:bg-forest/90",
              )}
            >
              Browse courses
            </Link>
          </div>
        </div>
      </Container>
    </section>
  );
}
