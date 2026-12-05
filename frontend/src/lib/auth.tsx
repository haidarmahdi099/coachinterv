import { useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  useSyncExternalStore,
  type ReactNode,
} from "react";

import { getTokens, subscribeTokens, type TokenPair } from "./api/client";
import { authApi } from "./api/services";
import { readJwtIdentity } from "./format";

interface AuthValue {
  /** false until the browser has read stored tokens (avoids SSR/hydration flicker). */
  ready: boolean;
  tokens: TokenPair | null;
  isAuthenticated: boolean;
  identity: { name?: string; email?: string };
  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const qc = useQueryClient();
  const [ready, setReady] = useState(false);
  const tokens = useSyncExternalStore(subscribeTokens, getTokens, () => null);

  useEffect(() => setReady(true), []);

  // Any time tokens disappear (logout or failed refresh) drop cached private data.
  useEffect(() => {
    if (ready && !tokens) qc.clear();
  }, [ready, tokens, qc]);

  const login = useCallback(async (email: string, password: string) => {
    await authApi.login({ email, password });
  }, []);
  const logout = useCallback(() => authApi.logout(), []);

  const value = useMemo<AuthValue>(
    () => ({
      ready,
      tokens,
      isAuthenticated: !!tokens,
      identity: readJwtIdentity(tokens?.accessToken),
      login,
      logout,
    }),
    [ready, tokens, login, logout],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used inside <AuthProvider>");
  return ctx;
}

/** For public auth pages: bounce signed-in users to the dashboard. */
export function useRedirectIfAuthed() {
  const { ready, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  useEffect(() => {
    if (ready && isAuthenticated) void navigate({ to: "/app", replace: true });
  }, [ready, isAuthenticated, navigate]);
}
