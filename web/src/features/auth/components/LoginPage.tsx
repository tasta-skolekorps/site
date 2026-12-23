import { useRef, useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { useDocumentTitle } from '../../../shared/hooks/useDocumentTitle';
import { useLogin } from '../hooks/useSession';
import { loginErrorMessage } from '../loginErrorMessage';
import { ApiError } from '../services/authService';

export default function LoginPage() {
  useDocumentTitle('Logg inn');
  const navigate = useNavigate();
  const location = useLocation();
  const login = useLogin();
  const input = useRef<HTMLInputElement>(null);
  const [password, setPassword] = useState('');
  const [isEmpty, setIsEmpty] = useState(false);

  let errorCode: string | undefined;
  if (isEmpty) {
    errorCode = 'password_required';
  } else if (login.error) {
    errorCode =
      login.error instanceof ApiError ? login.error.code : 'unavailable';
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (login.isPending) {
      return;
    }

    setIsEmpty(!password);
    if (!password) {
      input.current?.focus();
      return;
    }

    try {
      await login.mutateAsync(password);
    } catch {
      input.current?.focus();
      input.current?.select();
      return;
    }

    const from = (location.state as { from?: string } | null)?.from;
    await navigate(from ?? '/', { replace: true });
  }

  return (
    <>
      <h1>Logg inn</h1>
      <p>Bruk medlemspassordet eller administratorpassordet.</p>
      <form className="form" onSubmit={submit} noValidate>
        <label htmlFor="password">Passord</label>
        <input
          ref={input}
          id="password"
          name="password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          aria-invalid={errorCode ? true : undefined}
          aria-describedby={errorCode ? 'login-error' : undefined}
        />
        {errorCode && (
          <p id="login-error" className="error" role="alert">
            {loginErrorMessage(errorCode)}
          </p>
        )}
        <button type="submit" className="button">
          {login.isPending ? 'Logger inn…' : 'Logg inn'}
        </button>
      </form>
    </>
  );
}
