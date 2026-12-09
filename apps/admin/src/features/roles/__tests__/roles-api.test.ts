import { describe, expect, it } from 'vitest';
import { permissionArea } from '../roles-api';

describe('permissionArea', () => {
  it('groups a permission by the part before the first dot', () => {
    expect(permissionArea('notes.read')).toBe('notes');
    expect(permissionArea('users.write')).toBe('users');
  });
});
