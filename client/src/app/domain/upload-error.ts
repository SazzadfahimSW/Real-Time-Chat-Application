export function uploadErrorMessage(failure: unknown): string {
  const problem = failure as { status?: number; error?: unknown } | null;
  const status = typeof problem?.status === 'number' ? problem.status : -1;
  const body = problem?.error;

  if (typeof body === 'object' && body !== null) {
    const message = (body as { message?: unknown }).message;

    if (typeof message === 'string' && message.trim().length > 0) return message;
  }

  if (status === 503) return 'Attachments are unavailable right now.';
  if (status === 413) return 'That file is too large.';
  if (status === 404) return 'That conversation is no longer available.';
  if (status === 401 || status === 403) return 'Your session expired. Sign in again.';
  if (status === 0) return 'Upload failed — check your connection.';

  return 'Upload failed.';
}
