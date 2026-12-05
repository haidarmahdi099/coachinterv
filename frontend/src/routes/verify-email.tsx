import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";

import { AuthShell, Field, FormError } from "@/components/app/auth-shell";
import { Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { authApi } from "@/lib/api/services";

export const Route = createFileRoute("/verify-email")({
  validateSearch: (s: Record<string, unknown>): { email?: string } =>
    typeof s["email"] === "string" ? { email: s["email"] } : {},
  head: () => ({ meta: [{ title: "Verify email — CoachInterv" }] }),
  component: VerifyEmailPage,
});

function VerifyEmailPage() {
  const search = Route.useSearch();
  const navigate = useNavigate();
  const [email, setEmail] = useState(search.email ?? "");
  const [code, setCode] = useState("");
  const [busy, setBusy] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      const res = await authApi.verifyEmail({ email: email.trim(), code: code.trim() });
      toast.success(res?.message ?? "Email verified. You can sign in now.");
      await navigate({ to: "/login" });
    } catch (err) {
      setError(errorMessage(err, "That code didn't work."));
    } finally {
      setBusy(false);
    }
  }

  async function resend() {
    if (!email.trim() || resending) return;
    setResending(true);
    try {
      const res = await authApi.resendVerification({ email: email.trim() });
      toast.success(res?.message ?? "A new code is on its way.");
    } catch (err) {
      toast.error(errorMessage(err, "Couldn't resend the code."));
    } finally {
      setResending(false);
    }
  }

  return (
    <AuthShell
      title="Verify your email"
      sub="Enter the code we sent to your inbox."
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
          label="Verification code"
          inputMode="numeric"
          autoComplete="one-time-code"
          required
          value={code}
          onChange={(e) => setCode(e.target.value)}
        />
        <FormError message={error} />
        <Button
          type="submit"
          className="w-full rounded-full"
          size="lg"
          disabled={busy || !email || !code}
        >
          {busy && <Spinner />} Verify
        </Button>
        <Button
          type="button"
          variant="ghost"
          className="w-full"
          disabled={!email || resending}
          onClick={() => void resend()}
        >
          {resending && <Spinner />} Resend code
        </Button>
      </form>
    </AuthShell>
  );
}
