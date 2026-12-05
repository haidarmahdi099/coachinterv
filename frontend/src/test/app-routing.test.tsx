import { QueryClient } from "@tanstack/react-query";
import { createRouter, rootRouteId } from "@tanstack/react-router";
import { describe, expect, it } from "vitest";

import { routeTree } from "@/routeTree.gen";

// Match routes without running loaders or rendering: loaders may need a server or
// network the test run lacks, and jsdom never loads the stylesheets React waits on.
const router = createRouter({ routeTree, context: { queryClient: new QueryClient() } });
const pathFor = (path: string) => {
  const match = router.matchRoutes(path).at(-1);
  return match ? router.routesById[match.routeId]?.fullPath : undefined;
};

describe("App routing", () => {
  it.each([
    ["/", "/"],
    ["/login", "/login"],
    ["/register", "/register"],
    ["/verify-email", "/verify-email"],
    ["/forgot-password", "/forgot-password"],
    ["/reset-password", "/reset-password"],
    ["/app", "/app/"],
    ["/app/profile", "/app/profile"],
    ["/app/discovery", "/app/discovery/"],
    ["/app/discovery/abc", "/app/discovery/$id"],
    ["/app/plans", "/app/plans/"],
    ["/app/plans/abc", "/app/plans/$id"],
    ["/app/interviews", "/app/interviews/"],
    ["/app/interviews/abc", "/app/interviews/$id"],
    ["/app/evaluations/abc", "/app/evaluations/$sessionId"],
  ])("matches %s to its page", (path, id) => {
    expect(pathFor(path)).toBe(id);
    expect(router.matchRoutes(path).at(-1)?.routeId).not.toBe(rootRouteId);
  });
});
