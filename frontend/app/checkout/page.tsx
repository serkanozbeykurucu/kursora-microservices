import Link from "next/link";
import { redirect } from "next/navigation";

import { CheckoutForm } from "@/components/checkout/CheckoutForm";
import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { getCart } from "@/lib/api/ordering";
import { formatPricePln } from "@/lib/format";
import { cn } from "@/lib/utils";

export default async function CheckoutPage() {
  const cart = await getCart();

  if (cart.items.length === 0) {
    redirect("/cart");
  }

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Checkout
        </h1>
        <p className="text-muted-foreground">
          Review your cart and complete the mock payment.
        </p>
      </div>

      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_24rem]">
        <section className="space-y-4 rounded-2xl border border-border bg-card p-6">
          <h2 className="font-display text-2xl font-semibold text-ink">
            Order summary
          </h2>
          <ul className="divide-y divide-border/70">
            {cart.items.map((item) => (
              <li
                key={item.courseId}
                className="flex items-start justify-between gap-4 py-3"
              >
                <div className="min-w-0">
                  <p className="font-medium text-ink">{item.title}</p>
                  <Link
                    href={`/courses/${item.courseId}`}
                    className="text-sm text-forest underline-offset-4 hover:underline"
                  >
                    View course
                  </Link>
                </div>
                <p className="shrink-0 font-medium text-ink">
                  {formatPricePln(item.price)}
                </p>
              </li>
            ))}
          </ul>
          <div className="flex items-baseline justify-between border-t border-border pt-4">
            <span className="text-sm text-muted-foreground">Total</span>
            <span className="font-display text-3xl font-semibold text-ink">
              {formatPricePln(cart.totalAmount)}
            </span>
          </div>
          <Link
            href="/cart"
            className={cn(
              buttonVariants({ variant: "ghost", size: "sm" }),
              "px-0 text-muted-foreground",
            )}
          >
            Back to cart
          </Link>
        </section>

        <section className="h-fit rounded-2xl border border-border bg-card p-6">
          <h2 className="mb-5 font-display text-2xl font-semibold text-ink">
            Payment
          </h2>
          <CheckoutForm />
        </section>
      </div>
    </Container>
  );
}
