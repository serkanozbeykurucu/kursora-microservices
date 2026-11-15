import Link from "next/link";

import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { OrderListItem } from "@/components/orders/OrderListItem";
import { buttonVariants } from "@/components/ui/button";
import { getOrders } from "@/lib/api/ordering";
import { cn } from "@/lib/utils";

type OrdersPageProps = {
  searchParams: Promise<{ pageNumber?: string }>;
};

export default async function OrdersPage({ searchParams }: OrdersPageProps) {
  const params = await searchParams;
  const pageNumber = Math.max(1, Number(params.pageNumber ?? "1") || 1);
  const ordersPage = await getOrders(pageNumber, 10);

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Orders
        </h1>
        <p className="text-muted-foreground">
          Your purchase history and payment outcomes.
        </p>
      </div>

      {ordersPage.items.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">No orders yet.</p>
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
        <>
          <ul className="rounded-2xl border border-border bg-card px-5 sm:px-6">
            {ordersPage.items.map((order) => (
              <OrderListItem key={order.id} order={order} />
            ))}
          </ul>
          <Pagination
            pageNumber={ordersPage.pageNumber}
            totalPages={ordersPage.totalPages}
            hasPreviousPage={ordersPage.hasPreviousPage}
            hasNextPage={ordersPage.hasNextPage}
            buildHref={(nextPage) =>
              nextPage <= 1 ? "/orders" : `/orders?pageNumber=${nextPage}`
            }
          />
        </>
      )}
    </Container>
  );
}
