import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";

import { AuthShell, Field, FormError } from "@/components/app/auth-shell";
import { Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { errorMessage, isApiError } from "@/lib/api/client";
import { authApi } from "@/lib/api/services";
import { useRedirectIfAuthed } from "@/lib/auth";

export const Route = createFileRoute("/register")({
  head: () => ({ meta: [{ title: "Create account — CoachInterv" }] }),
  component: RegisterPage,
});

function RegisterPage() {
  useRedirectIfAuthed();
  const navigate = useNavigate();
  const [username, setUsername] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [fields, setFields] = useState<Record<string, string[]>>({});

  const fieldError = (...keys: string[]) => {
    for (const [k, v] of Object.entries(fields)) if (keys.includes(k.toLowerCase())) return v[0];
    return undefined;
  };

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    setFields({});
    try {
      const res = await authApi.register({
        username: username.trim(),
        email: email.trim(),
        password,
      });
      toast.success(res?.message ?? "Account created. Check your email for a verification code.");
      await navigate({ to: "/verify-email", search: { email: email.trim() } });
    } catch (err) {
      if (isApiError(err)) setFields(err.fieldErrors);
      setError(errorMessage(err, "Couldn't create your account."));
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Create your account"
      sub="Takes a minute. We'll email you a code to verify it."
      footer={
        <>
          Already have an account?{" "}
          <Link to="/login" className="font-medium text-primary hover:underline">
            Sign in
          </Link>
        </>
      }
    >
      <form onSubmit={onSubmit} className="space-y-5" noValidate>
        <Field
          id="username"
          label="Username"
          autoComplete="username"
          required
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          error={fieldError("username")}
        />
        <Field
          id="email"
          label="Email"
          type="email"
          autoComplete="email"
          required
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={fieldError("email")}
        />
        <Field
          id="password"
          label="Password"
          type="password"
          autoComplete="new-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={fieldError("password")}
          hint="Use a long, unique password."
        />
        <FormError message={error} />
        <Button
          type="submit"
          className="w-full rounded-full"
          size="lg"
          disabled={busy || !username || !email || !password}
        >
          {busy && <Spinner />} Create account
        </Button>
      </form>
    </AuthShell>
  );
}
