import { describe, expect, it } from 'vitest';
import { ApiError } from '../api/client';

describe('ApiError', () => {
  it('prefers problem.detail, then first field error, then title, then status fallback', () => {
    expect(new ApiError(400, { detail: 'Invalid ZIP code.', title: 'Bad Request' }).message).toBe('Invalid ZIP code.');
    expect(new ApiError(422, { errors: { q: ['Query is required.'] }, title: 'Validation' }).message).toBe('Query is required.');
    expect(new ApiError(404, { title: 'Not Found' }).message).toBe('Not Found');
    expect(new ApiError(503, null).message).toBe('Request failed (503).');
  });
});
