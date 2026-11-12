import "server-only";

import { cookies } from "next/headers";

import { ApiError } from "@/lib/api/errors";
import type { ResponseEnvelope } from "@/lib/api/types";
import { ACCESS_TOKEN_COOKIE } from "@/lib/auth/constants";

export type GatewayFetchOptions = {
  method?: string;
  body?: unknown;
  headers?: HeadersInit;
  auth?: boolean;
  cache?: RequestCache;
  next?: NextFetchRequestConfig;
  signal?: AbortSignal;
};

function getGatewayBaseUrl(): string {
  return process.env.GATEWAY_URL ?? "http://localhost:5000";
}

export async function gatewayFetchRaw(
  path: string,
  options: GatewayFetchOptions = {},
): Promise<Response> {
  const headers = new Headers(options.headers);
  headers.set("Accept", "application/json");

  if (options.body !== undefined && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const shouldAttachAuth = options.auth !== false;
  if (shouldAttachAuth) {
    const cookieStore = await cookies();
    const accessToken = cookieStore.get(ACCESS_TOKEN_COOKIE)?.value;
    if (accessToken) {
      headers.set("Authorization", `Bearer ${accessToken}`);
    }
  }

  const url = `${getGatewayBaseUrl()}${path}`;

  return fetch(url, {
    method: options.method ?? (options.body !== undefined ? "POST" : "GET"),
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    cache: options.cache,
    next: options.next,
    signal: options.signal,
  });
}

export async function gatewayFetch<T>(
  path: string,
  options: GatewayFetchOptions = {},
): Promise<T> {
  const response = await gatewayFetchRaw(path, options);

  let envelope: ResponseEnvelope<T> | null = null;
  try {
    envelope = (await response.json()) as ResponseEnvelope<T>;
  } catch {
    throw new ApiError(
      response.status,
      response.ok
        ? "Unexpected empty response from the gateway."
        : "The gateway returned an invalid response.",
    );
  }

  const responseCode = envelope.responseCode ?? response.status;
  const isSuccess = responseCode >= 200 && responseCode < 300;

  if (!isSuccess) {
    throw new ApiError(
      responseCode,
      envelope.message || "Request failed.",
    );
  }

  return envelope.data as T;
}
