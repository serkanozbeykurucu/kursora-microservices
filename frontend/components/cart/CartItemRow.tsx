import Link from "next/link";

import { RemoveCartItemButton } from "@/components/cart/RemoveCartItemButton";
import { CourseThumbnail } from "@/components/courses/CourseThumbnail";
import type { CartItem } from "@/lib/api/types";
import { formatPricePln } from "@/lib/format";

type CartItemRowProps = {
  item: CartItem;
};

export function CartItemRow({ item }: CartItemRowProps) {
  return (
    <li className="flex flex-col gap-4 border-b border-border/70 py-5 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex min-w-0 flex-1 gap-4">
        <div className="w-28 shrink-0 sm:w-36">
          <CourseThumbnail
            title={item.title}
            thumbnailUrl={item.thumbnailUrl}
            className="relative aspect-video overflow-hidden rounded-xl"
          />
        </div>
        <div className="min-w-0 space-y-2">
          <Link
            href={`/courses/${item.courseId}`}
            className="font-display text-lg font-semibold text-ink transition-colors hover:text-forest"
          >
            {item.title}
          </Link>
          <p className="font-medium text-ink">{formatPricePln(item.price)}</p>
          <RemoveCartItemButton courseId={item.courseId} />
        </div>
      </div>
    </li>
  );
}
