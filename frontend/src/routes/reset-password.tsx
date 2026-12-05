import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";

import { AuthShell, Field, FormError } from "@/components/app/auth-shell";
import { Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { authApi } from "@/lib/api/services";

export const Route = createFileRoute("/reset-password")({
  validateSearch: (s: Record<string, unknown>): { email?: string } =>
    typeof s["email"] === "string" ? { email: s["email"] } : {},
  head: () => ({ meta: [{ title: "Set new password — CoachInterv" }] }),
  component: ResetPasswordPage,
});

function ResetPasswordPage() {
  const search = Route.useSearch();
  const navigate = useNavigate();
  const [email, setEmail] = useState(search.email ?? "");
  const [code, setCode] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      const res = await authApi.resetPassword({
        email: email.trim(),
        code: code.trim(),
        newPassword: password,
      });
      toast.success(res?.message ?? "Password updated. Sign in with your new password.");
      await navigate({ to: "/login" });
    } catch (err) {
      setError(errorMessage(err, "Couldn't reset your password."));
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Set a new password"
      sub="Enter the code from your email and choose a new password."
      footer={
        <Link to="/login" className="font-medium text-primary hover:underline">
          Back to sign in
        </Link>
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
          id="code"
          label="Reset code"
          inputMode="numeric"
          autoComplete="one-time-code"
          required
          value={code}
          onChange={(e) => setCode(e.target.value)}
        />
        <Field
          id="password"
          label="New password"
          type="password"
          autoComplete="new-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        <FormError message={error} />
        <Button
          type="submit"
          className="w-full rounded-full"
          size="lg"
          disabled={busy || !email || !code || !password}
        >
          {busy && <Spinner />} Update password
        </Button>
      </form>
    </AuthShell>
  );
}
