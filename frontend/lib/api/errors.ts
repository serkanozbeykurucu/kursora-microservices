export class ApiError extends Error {
  readonly responseCode: number;

  constructor(responseCode: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.responseCode = responseCode;
  }
}

export function getDisplayErrorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return "Something went wrong. Please try again.";
  }

  if (
    error.responseCode === 400 ||
    error.responseCode === 409 ||
    error.responseCode === 422
  ) {
    return error.message;
  }

  switch (error.responseCode) {
    case 401:
      return "Sign in to continue.";
    case 403:
      return "You do not have permission to do that.";
    case 404:
      return "We could not find what you were looking for.";
    case 429:
      return "Too many requests. Please wait a moment and try again.";
    case 503:
      return "A service is temporarily unavailable. Please try again shortly.";
    default:
      return "Something went wrong. Please try again.";
  }
}
