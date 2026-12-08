import { HttpErrorResponse } from '@angular/common/http';

interface ProblemDetails {
  title?: string;
  errors?: Record<string, string[]>;
}

export function errorMessage(
  error: unknown,
  fallback = 'Something went wrong. Please try again.',
): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }

  if (error.status === 0) {
    return 'The server is not reachable.';
  }

  const problem = error.error as ProblemDetails | null;
  const validation = problem?.errors ? Object.values(problem.errors).flat() : [];
  if (validation.length > 0) {
    return validation.join(' ');
  }

  return problem?.title ?? fallback;
}
