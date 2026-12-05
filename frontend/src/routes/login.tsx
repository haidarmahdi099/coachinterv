import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState, type FormEvent } from "react";

import { AuthShell, Field, FormError } from "@/components/app/auth-shell";
import { Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { isApiError, errorMessage } from "@/lib/api/client";
import { useAuth, useRedirectIfAuthed } from "@/lib/auth";

export const Route = createFileRoute("/login")({
  head: () => ({ meta: [{ title: "Sign in — CoachInterv" }] }),
  component: LoginPage,
});

function LoginPage() {
  useRedirectIfAuthed();
  const { login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [unverified, setUnverified] = useState(false);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    setUnverified(false);
    try {
      await login(email.trim(), password);
      await navigate({ to: "/app" });
    } catch (err) {
      const msg = errorMessage(err, "Couldn't sign you in.");
      setError(isApiError(err) && err.status === 401 ? "Incorrect email or password." : msg);
      setUnverified(/verif|confirm/i.test(msg));
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Welcome back"
      sub="Sign in to continue your interview practice."
      footer={
        <>
          New here?{" "}
          <Link to="/register" className="font-medium text-primary hover:underline">
            Create an account
          </Link>
        </>
      }
    >
      <form onSubmit={onSubmit} className="space-y-5" noValidate>
        <Field
          id="email"
          label="Email"
          type="email"
          autoComplete="email"
          required
          value={email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <Field
          id="password"
          label="Password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        <div className="text-right text-sm">
          <Link to="/forgot-password" className="text-muted-foreground hover:text-foreground">
            Forgot password?
          </Link>
        </div>
        <FormError message={error} />
        {unverified && (
          <p className="text-sm text-muted-foreground">
            Your email isn't verified yet.{" "}
            <Link
              to="/verify-email"
              search={email ? { email: email.trim() } : {}}
              className="font-medium text-primary hover:underline"
            >
              Enter your code
            </Link>
            .
          </p>
        )}
        <Button
          type="submit"
          className="w-full rounded-full"
          size="lg"
          disabled={busy || !email || !password}
        >
          {busy && <Spinner />} Sign in
        </Button>
      </form>
    </AuthShell>
  );
}
