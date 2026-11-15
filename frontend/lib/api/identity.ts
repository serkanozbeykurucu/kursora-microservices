import "server-only";

import { gatewayFetch, gatewayFetchRaw } from "@/lib/api/gateway";
import { ApiError } from "@/lib/api/errors";
import type {
  IdentityTokenResponse,
  Paginated,
  RegisteredUser,
  RegisterableRole,
  UpdateUserInput,
  User,
  UserSearchParams,
} from "@/lib/api/types";
import { RegisterableRoleValue } from "@/lib/api/types";

export type LoginCredentials = {
  email: string;
  password: string;
};

export type RegisterPayload = {
  email: string;
  password: string;
  fullName: string;
  role: RegisterableRole;
};

async function readIdentityTokenResponse(
  response: Response,
): Promise<IdentityTokenResponse> {
  let payload: IdentityTokenResponse | { title?: string; detail?: string } | null =
    null;

  try {
    payload = (await response.json()) as
      | IdentityTokenResponse
      | { title?: string; detail?: string };
  } catch {
    throw new ApiError(
      response.status,
      response.ok
        ? "Unexpected empty response from Identity."
        : "Invalid credentials.",
    );
  }

  if (!response.ok) {
    const problem = payload as { title?: string; detail?: string };
    throw new ApiError(
      response.status,
      problem.detail || problem.title || "Invalid credentials.",
    );
  }

  return payload as IdentityTokenResponse;
}

export async function loginWithPassword(
  credentials: LoginCredentials,
): Promise<IdentityTokenResponse> {
  const response = await gatewayFetchRaw("/identity/api/v1/auth/login", {
    method: "POST",
    body: credentials,
    auth: false,
    cache: "no-store",
  });

  return readIdentityTokenResponse(response);
}

export async function refreshTokens(
  refreshToken: string,
): Promise<IdentityTokenResponse> {
  const response = await gatewayFetchRaw("/identity/api/v1/auth/refresh", {
    method: "POST",
    body: { refreshToken },
    auth: false,
    cache: "no-store",
  });

  return readIdentityTokenResponse(response);
}

export async function registerAccount(
  payload: RegisterPayload,
): Promise<RegisteredUser> {
  return gatewayFetch<RegisteredUser>("/identity/api/v1/auth/registration", {
    method: "POST",
    body: {
      email: payload.email,
      password: payload.password,
      fullName: payload.fullName,
      role: RegisterableRoleValue[payload.role],
    },
    auth: false,
    cache: "no-store",
  });
}

export async function logoutSession(): Promise<void> {
  await gatewayFetch<unknown>("/identity/api/v1/auth/logout", {
    method: "POST",
    cache: "no-store",
  });
}

export async function getCurrentUserProfile(): Promise<User> {
  return gatewayFetch<User>("/identity/api/v1/users/me", {
    cache: "no-store",
  });
}

function toUserSearchQuery(params: UserSearchParams): string {
  const query = new URLSearchParams();

  if (params.search) {
    query.set("search", params.search);
  }
  if (params.role) {
    query.set("role", params.role);
  }
  if (params.pageNumber !== undefined) {
    query.set("pageNumber", String(params.pageNumber));
  }
  if (params.pageSize !== undefined) {
    query.set("pageSize", String(params.pageSize));
  }

  const serialized = query.toString();
  return serialized.length > 0 ? `?${serialized}` : "";
}

export async function getUsers(
  params: UserSearchParams = {},
): Promise<Paginated<User>> {
  const query = toUserSearchQuery(params);
  return gatewayFetch<Paginated<User>>(`/identity/api/v1/users${query}`, {
    cache: "no-store",
  });
}

export async function getUserById(userId: string): Promise<User> {
  return gatewayFetch<User>(
    `/identity/api/v1/users/${encodeURIComponent(userId)}`,
    {
      cache: "no-store",
    },
  );
}

export async function updateUser(
  userId: string,
  input: UpdateUserInput,
): Promise<User> {
  return gatewayFetch<User>(
    `/identity/api/v1/users/${encodeURIComponent(userId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function deleteUser(userId: string): Promise<void> {
  await gatewayFetch<unknown>(
    `/identity/api/v1/users/${encodeURIComponent(userId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}
