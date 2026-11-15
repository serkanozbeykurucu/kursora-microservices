import { MarkAsReadButton } from "@/components/notifications/MarkAsReadButton";
import type { AppNotification } from "@/lib/api/types";
import { formatDateTime } from "@/lib/format";
import { cn } from "@/lib/utils";

type NotificationRowProps = {
  notification: AppNotification;
};

export function NotificationRow({ notification }: NotificationRowProps) {
  const isUnread = !notification.readAt;

  return (
    <li
      className={cn(
        "border-b border-border/70 py-5 last:border-b-0",
        isUnread && "bg-forest/[0.03]",
      )}
    >
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="font-display text-lg font-semibold text-ink">
              {notification.title}
            </h2>
            {isUnread ? (
              <span className="rounded-full bg-forest px-2 py-0.5 text-[0.65rem] font-semibold uppercase tracking-wide text-chalk">
                New
              </span>
            ) : null}
          </div>
          <p className="text-sm leading-relaxed text-muted-foreground">
            {notification.body}
          </p>
          <p className="text-xs text-muted-foreground">
            {formatDateTime(notification.createdAt)}
            <span className="mx-2 text-border">/</span>
            {notification.type}
          </p>
        </div>
        {isUnread ? (
          <MarkAsReadButton notificationId={notification.id} />
        ) : null}
      </div>
    </li>
  );
}
