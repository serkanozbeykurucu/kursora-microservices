import { cn } from "@/lib/utils";

type OrderStatusBadgeProps = {
  status: string;
};

export function OrderStatusBadge({ status }: OrderStatusBadgeProps) {
  const isPaid = status === "Paid";
  const isFailed = status === "PaymentFailed";

  return (
    <span
      className={cn(
        "inline-flex rounded-full px-2.5 py-0.5 text-xs font-medium",
        isPaid && "bg-forest/10 text-forest",
        isFailed && "bg-destructive/10 text-destructive",
        !isPaid && !isFailed && "bg-muted text-muted-foreground",
      )}
    >
      {status}
    </span>
  );
}
