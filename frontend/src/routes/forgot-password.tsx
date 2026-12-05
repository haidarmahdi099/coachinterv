import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";

import { AuthShell, Field, FormError } from "@/components/app/auth-shell";
import { Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { authApi } from "@/lib/api/services";

export const Route = createFileRoute("/forgot-password")({
  head: () => ({ meta: [{ title: "Forgot password — CoachInterv" }] }),
  component: ForgotPasswordPage,
});

function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      const res = await authApi.forgotPassword({ email: email.trim() });
      toast.success(res?.message ?? "If that email exists, a reset code has been sent.");
      await navigate({ to: "/reset-password", search: { email: email.trim() } });
    } catch (err) {
      setError(errorMessage(err, "Couldn't send a reset code."));
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Reset your password"
      sub="We'll email you a code to set a new one."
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
        <FormError message={error} />
        <Button type="submit" className="w-full rounded-full" size="lg" disabled={busy || !email}>
          {busy && <Spinner />} Send code
        </Button>
      </form>
    </AuthShell>
  );
}
