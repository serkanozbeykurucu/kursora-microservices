import Link from "next/link";

import { OrderStatusBadge } from "@/components/orders/OrderStatusBadge";
import type { Order } from "@/lib/api/types";
import { formatDateTime, formatPricePln } from "@/lib/format";

type OrderListItemProps = {
  order: Order;
};

export function OrderListItem({ order }: OrderListItemProps) {
  return (
    <li className="border-b border-border/70 py-5 last:border-b-0">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="space-y-1">
          <Link
            href={`/orders/${order.id}`}
            className="font-display text-xl font-semibold text-ink transition-colors hover:text-forest"
          >
            {order.orderNumber}
          </Link>
          <p className="text-sm text-muted-foreground">
            {formatDateTime(order.createdAt)}
            <span className="mx-2 text-border">/</span>
            {order.items.length} item{order.items.length === 1 ? "" : "s"}
          </p>
        </div>
        <div className="flex items-center gap-3">
          <OrderStatusBadge status={order.status} />
          <p className="font-medium text-ink">
            {formatPricePln(order.totalAmount)}
          </p>
        </div>
      </div>
    </li>
  );
}
