import Link from "next/link";
import { notFound } from "next/navigation";

import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { ApiError } from "@/lib/api/errors";
import { getOrderById } from "@/lib/api/ordering";
import { formatPricePln } from "@/lib/format";
import { cn } from "@/lib/utils";

type CheckoutSuccessPageProps = {
  searchParams: Promise<{ orderId?: string }>;
};

export default async function CheckoutSuccessPage({
  searchParams,
}: CheckoutSuccessPageProps) {
  const { orderId } = await searchParams;

  if (!orderId) {
    notFound();
  }

  let order;
  try {
    order = await getOrderById(orderId);
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      notFound();
    }

    throw error;
  }

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-3">
        <p className="text-sm font-medium text-forest">Payment successful</p>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Order {order.orderNumber}
        </h1>
        <p className="max-w-xl text-muted-foreground">
          Your courses are ready. A confirmation was sent to your inbox and
          notifications.
        </p>
      </div>

      <section className="space-y-4 rounded-2xl border border-border bg-card p-6">
        <div className="flex flex-wrap items-baseline justify-between gap-3">
          <span className="text-sm text-muted-foreground">Status</span>
          <span className="font-medium text-forest">{order.status}</span>
        </div>
        <ul className="divide-y divide-border/70">
          {order.items.map((item) => (
            <li
              key={item.courseId}
              className="flex items-start justify-between gap-4 py-3"
            >
              <p className="font-medium text-ink">{item.title}</p>
              <p className="shrink-0 text-ink">{formatPricePln(item.price)}</p>
            </li>
          ))}
        </ul>
        <div className="flex items-baseline justify-between border-t border-border pt-4">
          <span className="text-sm text-muted-foreground">Total paid</span>
          <span className="font-display text-3xl font-semibold text-ink">
            {formatPricePln(order.totalAmount)}
          </span>
        </div>
      </section>

      <div className="flex flex-wrap gap-3">
        <Link
          href="/my-courses"
          className={cn(
            buttonVariants({ size: "lg" }),
            "btn-press h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
          )}
        >
          Go to my courses
        </Link>
        <Link
          href={`/orders/${order.id}`}
          className={cn(
            buttonVariants({ variant: "outline", size: "lg" }),
            "h-11 rounded-full",
          )}
        >
          View order
        </Link>
        <Link
          href="/notifications"
          className={cn(
            buttonVariants({ variant: "ghost", size: "lg" }),
            "h-11 rounded-full",
          )}
        >
          Notifications
        </Link>
      </div>
    </Container>
  );
}
