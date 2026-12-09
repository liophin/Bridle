import { describe, expect, it } from 'vitest';
import { userFormSchema } from '../user-form';
import { parseUsersParams, serializeUsersParams } from '../users-params';

describe('users list params', () => {
  it('falls back to defaults and round-trips through the URL', () => {
    expect(parseUsersParams(new URLSearchParams('status=maybe&sort=x'))).toMatchObject({
      status: 'all',
      sort: 'name',
      page: 1,
    });
    const params = parseUsersParams(new URLSearchParams('q=ann&status=inactive&sort=email&page=2'));
    expect(serializeUsersParams(params).toString()).toBe('q=ann&status=inactive&sort=email&page=2');
  });
});

describe('user form', () => {
  it('asks for a password only when creating', () => {
    const values = { email: 'a@example.test', displayName: 'A', password: '', roleId: 'r' };
    expect(userFormSchema(true).safeParse(values).success).toBe(false);
    expect(userFormSchema(false).safeParse(values).success).toBe(true);
  });
});
