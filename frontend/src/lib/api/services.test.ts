import { afterEach, describe, expect, it, vi } from "vitest";

import { extractTokens } from "./client";
import { authApi, totalCount, unwrapList } from "./services";
import { actionLabel, isTerminal, messageRole, statusTone } from "../format";

describe("API helpers", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("unwraps arrays and paged envelopes", () => {
    expect(unwrapList([1, 2])).toEqual([1, 2]);
    expect(unwrapList({ items: [1], totalCount: 7 })).toEqual([1]);
    expect(totalCount({ items: [], totalCount: 7 })).toBe(7);
    expect(unwrapList(null)).toEqual([]);
  });

  it("reads flat or nested token pairs", () => {
    expect(extractTokens({ accessToken: "a", refreshToken: "r" })?.accessToken).toBe("a");
    expect(
      extractTokens({ message: "ok", tokens: { accessToken: "a", refreshToken: "r" } })
        ?.refreshToken,
    ).toBe("r");
    expect(extractTokens({ message: "no tokens" })).toBeNull();
  });

  it("resends verification through the backend route", async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ message: "sent" }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      }),
    );
    vi.stubGlobal("fetch", fetchMock);

    await authApi.resendVerification({ email: "candidate@example.com" });

    expect(fetchMock.mock.calls[0]?.[0]).toBe("/api/auth/resend-verification-code");
    expect(JSON.parse(String(fetchMock.mock.calls[0]?.[1]?.body))).toEqual({
      email: "candidate@example.com",
    });
  });

  it("normalises roles, actions and status", () => {
    expect(messageRole({ id: "1", role: "Candidate" })).toBe("candidate");
    expect(messageRole({ id: "1", role: 2 })).toBe("assistant");
    expect(actionLabel(2)).toBe("Follow-up");
    expect(statusTone("Completed")).toBe("done");
    expect(isTerminal("Cancelled")).toBe(true);
    expect(isTerminal("InProgress")).toBe(false);
  });
});
