import { Link, Outlet, createFileRoute, useNavigate } from "@tanstack/react-router";
import {
  ClipboardList,
  LayoutDashboard,
  LogOut,
  Menu,
  MessageSquareText,
  Mic,
  UserRound,
  X,
} from "lucide-react";
import { useEffect, useState } from "react";

import { BrandMark, Spinner } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/lib/auth";

export const Route = createFileRoute("/app")({
  head: () => ({
    meta: [{ title: "Dashboard — CoachInterv" }, { name: "robots", content: "noindex" }],
  }),
  component: AppLayout,
});

const NAV = [
  { to: "/app", label: "Dashboard", icon: LayoutDashboard, exact: true },
  { to: "/app/profile", label: "My profile", icon: UserRound, exact: false },
  { to: "/app/discovery", label: "Discovery", icon: MessageSquareText, exact: false },
  { to: "/app/plans", label: "Interview plans", icon: ClipboardList, exact: false },
  { to: "/app/interviews", label: "Interviews", icon: Mic, exact: false },
] as const;

function AppLayout() {
  const { ready, isAuthenticated, identity, logout } = useAuth();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);

  useEffect(() => {
    if (ready && !isAuthenticated) void navigate({ to: "/login", replace: true });
  }, [ready, isAuthenticated, navigate]);

  if (!ready || !isAuthenticated) {
    return (
      <div className="grid min-h-screen place-items-center bg-background text-muted-foreground">
        <Spinner className="h-6 w-6" />
      </div>
    );
  }

  const nav = (
    <nav className="space-y-1" aria-label="Main">
      {NAV.map((n) => (
        <Link
          key={n.to}
          to={n.to}
          activeOptions={{ exact: n.exact }}
          onClick={() => setOpen(false)}
          className="flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground"
          activeProps={{ className: "bg-secondary text-foreground" }}
        >
          <n.icon className="h-4 w-4" /> {n.label}
        </Link>
      ))}
    </nav>
  );

  const account = (
    <div className="space-y-3">
      <div className="px-3 text-sm">
        <p className="truncate font-medium">{identity.name ?? "Signed in"}</p>
        {identity.email && (
          <p className="truncate text-xs text-muted-foreground">{identity.email}</p>
        )}
      </div>
      <Button
        variant="ghost"
        className="w-full justify-start"
        onClick={() => void logout().then(() => navigate({ to: "/login" }))}
      >
        <LogOut /> Sign out
      </Button>
    </div>
  );

  return (
    <div className="min-h-screen bg-background text-foreground lg:grid lg:grid-cols-[17rem_1fr]">
      <aside className="sticky top-0 hidden h-screen flex-col justify-between border-r border-border bg-sidebar p-5 lg:flex">
        <div className="space-y-8">
          <BrandMark />
          {nav}
        </div>
        {account}
      </aside>

      <header className="glass sticky top-0 z-40 flex items-center justify-between border-x-0 border-t-0 px-4 py-3 lg:hidden">
        <BrandMark />
        <button onClick={() => setOpen((o) => !o)} aria-label="Toggle menu" aria-expanded={open}>
          {open ? <X /> : <Menu />}
        </button>
      </header>
      {open && (
        <div className="glass mx-4 mt-2 space-y-4 rounded-2xl p-4 lg:hidden">
          {nav}
          {account}
        </div>
      )}

      <main className="mx-auto w-full max-w-5xl px-5 py-10 lg:px-10">
        <Outlet />
      </main>
    </div>
  );
}
