import { ApiError } from '@bridle/api-client';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { apiClient } from '@/lib/api';
import { LoginPage } from '../LoginPage';

describe('LoginPage', () => {
  afterEach(() => vi.restoreAllMocks());

  it('validates before calling the API', async () => {
    const signIn = vi.spyOn(apiClient, 'signIn');
    render(
      <MemoryRouter>
        <LoginPage />
      </MemoryRouter>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(await screen.findByText('Enter a valid email address.')).toBeInTheDocument();
    expect(signIn).not.toHaveBeenCalled();
  });

  it('shows the translated reason when the API refuses the credentials', async () => {
    vi.spyOn(apiClient, 'signIn').mockRejectedValue(
      new ApiError({
        status: 401,
        code: 'auth.invalid_credentials',
        message: 'The email or password is incorrect.',
      }),
    );
    render(
      <MemoryRouter>
        <LoginPage />
      </MemoryRouter>,
    );

    await userEvent.type(screen.getByLabelText('Email'), 'admin@example.test');
    await userEvent.type(screen.getByLabelText('Password'), 'wrong-password');
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'That email and password do not match an account.',
    );
  });
});
