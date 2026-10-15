namespace Kursora.EventBus.Messages.Common;

public static class EventBusConstants
{
    public const string NotificationUserRegisteredQueue = "notification-user-registered";
    public const string NotificationOrderCompletedQueue = "notification-order-completed";
    public const string NotificationOrderPaymentFailedQueue = "notification-order-payment-failed";
    public const string NotificationCoursePublishedQueue = "notification-course-published";
    public const string OrderingUserDeletedQueue = "ordering-user-deleted";
    public const string ReviewOrderCompletedQueue = "review-order-completed";
    public const string ReviewUserDeletedQueue = "review-user-deleted";
    public const string CatalogOrderCompletedQueue = "catalog-order-completed";
    public const string CatalogCourseRatingUpdatedQueue = "catalog-course-rating-updated";
}
