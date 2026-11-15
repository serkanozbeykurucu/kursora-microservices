import "server-only";

import { ApiError } from "@/lib/api/errors";
import { gatewayFetch, gatewayFetchRaw } from "@/lib/api/gateway";
import type {
  Cart,
  CheckoutResult,
  Enrollment,
  EnrollmentCheck,
  Order,
  Paginated,
  ResponseEnvelope,
} from "@/lib/api/types";

export async function getCart(): Promise<Cart> {
  return gatewayFetch<Cart>("/ordering/api/v1/cart", {
    cache: "no-store",
  });
}

export async function addCartItem(courseId: string): Promise<Cart> {
  return gatewayFetch<Cart>("/ordering/api/v1/cart/items", {
    method: "POST",
    body: { courseId },
    cache: "no-store",
  });
}

export async function removeCartItem(courseId: string): Promise<Cart> {
  return gatewayFetch<Cart>(
    `/ordering/api/v1/cart/items/${encodeURIComponent(courseId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}

export async function clearCart(): Promise<void> {
  await gatewayFetch<unknown>("/ordering/api/v1/cart", {
    method: "DELETE",
    cache: "no-store",
  });
}

export async function checkoutWithEnvelope(
  cardNumber: string,
  idempotencyKey: string,
): Promise<CheckoutResult> {
  const response = await gatewayFetchRaw("/ordering/api/v1/checkout", {
    method: "POST",
    body: { cardNumber },
    headers: {
      "Idempotency-Key": idempotencyKey,
    },
    cache: "no-store",
  });

  let envelope: ResponseEnvelope<Order> | null = null;
  try {
    envelope = (await response.json()) as ResponseEnvelope<Order>;
  } catch {
    throw new ApiError(
      response.status,
      response.ok
        ? "Unexpected empty response from the gateway."
        : "The gateway returned an invalid response.",
    );
  }

  const responseCode = envelope.responseCode ?? response.status;
  const message = envelope.message || "Checkout failed.";

  if (responseCode === 201 && envelope.data) {
    return {
      outcome: "paid",
      order: envelope.data,
      message,
    };
  }

  if (responseCode === 422 && envelope.data) {
    return {
      outcome: "payment_failed",
      order: envelope.data,
      message,
    };
  }

  throw new ApiError(responseCode, message);
}

export async function getOrders(
  pageNumber = 1,
  pageSize = 10,
): Promise<Paginated<Order>> {
  const query = new URLSearchParams({
    pageNumber: String(pageNumber),
    pageSize: String(pageSize),
  });

  return gatewayFetch<Paginated<Order>>(
    `/ordering/api/v1/orders?${query.toString()}`,
    {
      cache: "no-store",
    },
  );
}

export async function getOrderById(orderId: string): Promise<Order> {
  return gatewayFetch<Order>(
    `/ordering/api/v1/orders/${encodeURIComponent(orderId)}`,
    {
      cache: "no-store",
    },
  );
}

export async function getMyEnrollments(
  pageNumber = 1,
  pageSize = 20,
): Promise<Paginated<Enrollment>> {
  const query = new URLSearchParams({
    pageNumber: String(pageNumber),
    pageSize: String(pageSize),
  });

  return gatewayFetch<Paginated<Enrollment>>(
    `/ordering/api/v1/enrollments/mine?${query.toString()}`,
    {
      cache: "no-store",
    },
  );
}

export async function checkEnrollment(
  courseId: string,
): Promise<EnrollmentCheck> {
  return gatewayFetch<EnrollmentCheck>(
    `/ordering/api/v1/enrollments/check?courseId=${encodeURIComponent(courseId)}`,
    {
      cache: "no-store",
    },
  );
}
