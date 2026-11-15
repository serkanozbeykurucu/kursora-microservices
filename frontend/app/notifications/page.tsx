import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { NotificationRow } from "@/components/notifications/NotificationRow";
import { getMyNotifications } from "@/lib/api/notifications";

type NotificationsPageProps = {
  searchParams: Promise<{ pageNumber?: string }>;
};

export default async function NotificationsPage({
  searchParams,
}: NotificationsPageProps) {
  const params = await searchParams;
  const pageNumber = Math.max(1, Number(params.pageNumber ?? "1") || 1);
  const notificationsPage = await getMyNotifications(pageNumber, 20);

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Notifications
        </h1>
        <p className="text-muted-foreground">
          Order confirmations, payment updates, and account messages.
        </p>
      </div>

      {notificationsPage.items.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">Your inbox is empty.</p>
        </div>
      ) : (
        <>
          <ul className="rounded-2xl border border-border bg-card px-5 sm:px-6">
            {notificationsPage.items.map((notification) => (
              <NotificationRow
                key={notification.id}
                notification={notification}
              />
            ))}
          </ul>
          <Pagination
            pageNumber={notificationsPage.pageNumber}
            totalPages={notificationsPage.totalPages}
            hasPreviousPage={notificationsPage.hasPreviousPage}
            hasNextPage={notificationsPage.hasNextPage}
            buildHref={(nextPage) =>
              nextPage <= 1
                ? "/notifications"
                : `/notifications?pageNumber=${nextPage}`
            }
          />
        </>
      )}
    </Container>
  );
}
