import Link from "next/link";
import { notFound } from "next/navigation";

import { Container } from "@/components/layout/Container";
import { OrderStatusBadge } from "@/components/orders/OrderStatusBadge";
import { buttonVariants } from "@/components/ui/button";
import { ApiError } from "@/lib/api/errors";
import { getOrderById } from "@/lib/api/ordering";
import { formatDateTime, formatPricePln } from "@/lib/format";
import { cn } from "@/lib/utils";

type OrderDetailPageProps = {
  params: Promise<{ id: string }>;
};

export default async function OrderDetailPage({
  params,
}: OrderDetailPageProps) {
  const { id } = await params;

  let order;
  try {
    order = await getOrderById(id);
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      notFound();
    }

    throw error;
  }

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-3">
        <Link
          href="/orders"
          className="text-sm text-forest underline-offset-4 hover:underline"
        >
          Back to orders
        </Link>
        <div className="flex flex-wrap items-center gap-3">
          <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
            {order.orderNumber}
          </h1>
          <OrderStatusBadge status={order.status} />
        </div>
        <p className="text-muted-foreground">
          Placed {formatDateTime(order.createdAt)}
          {order.paidAt ? ` · Paid ${formatDateTime(order.paidAt)}` : null}
        </p>
      </div>

      {order.failureReason ? (
        <p className="rounded-xl border border-destructive/30 bg-destructive/5 px-4 py-3 text-sm text-destructive">
          {order.failureReason}
        </p>
      ) : null}

      <section className="space-y-4 rounded-2xl border border-border bg-card p-6">
        <h2 className="font-display text-2xl font-semibold text-ink">Items</h2>
        <ul className="divide-y divide-border/70">
          {order.items.map((item) => (
            <li
              key={item.courseId}
              className="flex flex-col gap-2 py-3 sm:flex-row sm:items-center sm:justify-between"
            >
              <div>
                <p className="font-medium text-ink">{item.title}</p>
                <Link
                  href={`/courses/${item.courseId}`}
                  className="text-sm text-forest underline-offset-4 hover:underline"
                >
                  View course
                </Link>
              </div>
              <p className="font-medium text-ink">
                {formatPricePln(item.price)}
              </p>
            </li>
          ))}
        </ul>
        <div className="flex items-baseline justify-between border-t border-border pt-4">
          <span className="text-sm text-muted-foreground">Total</span>
          <span className="font-display text-3xl font-semibold text-ink">
            {formatPricePln(order.totalAmount)}
          </span>
        </div>
      </section>

      {order.status === "Paid" ? (
        <Link
          href="/my-courses"
          className={cn(
            buttonVariants({ size: "lg" }),
            "btn-press h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
          )}
        >
          Go to my courses
        </Link>
      ) : null}
    </Container>
  );
}
