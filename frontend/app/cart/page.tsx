import Link from "next/link";

import { CartItemRow } from "@/components/cart/CartItemRow";
import { ClearCartButton } from "@/components/cart/ClearCartButton";
import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { getCart } from "@/lib/api/ordering";
import { formatPricePln } from "@/lib/format";
import { cn } from "@/lib/utils";

export default async function CartPage() {
  const cart = await getCart();
  const hasItems = cart.items.length > 0;

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-2">
          <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
            Cart
          </h1>
          <p className="text-muted-foreground">
            {hasItems
              ? `${cart.items.length} course${cart.items.length === 1 ? "" : "s"} ready for checkout.`
              : "Your cart is empty."}
          </p>
        </div>
        {hasItems ? <ClearCartButton /> : null}
      </div>

      {!hasItems ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">
            Browse the catalog and add a course to get started.
          </p>
          <Link
            href="/courses"
            className={cn(
              buttonVariants({ size: "lg" }),
              "btn-press mt-6 h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
            )}
          >
            Browse courses
          </Link>
        </div>
      ) : (
        <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_20rem]">
          <ul className="rounded-2xl border border-border bg-card px-5 sm:px-6">
            {cart.items.map((item) => (
              <CartItemRow key={item.courseId} item={item} />
            ))}
          </ul>

          <aside className="h-fit space-y-5 rounded-2xl border border-border bg-card p-6">
            <div className="flex items-baseline justify-between gap-4">
              <span className="text-sm text-muted-foreground">Total</span>
              <span className="font-display text-3xl font-semibold text-ink">
                {formatPricePln(cart.totalAmount)}
              </span>
            </div>
            <Link
              href="/checkout"
              className={cn(
                buttonVariants({ size: "lg" }),
                "btn-press h-11 w-full rounded-full bg-forest text-chalk hover:bg-forest/90",
              )}
            >
              Proceed to checkout
            </Link>
          </aside>
        </div>
      )}
    </Container>
  );
}
