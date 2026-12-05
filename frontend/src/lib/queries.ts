import { keepPreviousData, useQuery } from "@tanstack/react-query";

import { isApiError, isNotFound } from "./api/client";
import {
  evaluationApi,
  planApi,
  profileApi,
  sessionApi,
  totalCount,
  unwrapList,
} from "./api/services";
import type { InterviewPlan, SessionDto, VoiceKind } from "./api/types";

/** Never retry auth/ownership/not-found errors; retry transient ones once. */
const retry = (count: number, e: unknown) =>
  !(isApiError(e) && [401, 403, 404].includes(e.status)) && count < 1;

export const useProfile = () =>
  useQuery({
    queryKey: ["profile"],
    retry,
    queryFn: async () => {
      try {
        return await profileApi.get();
      } catch (e) {
        if (isNotFound(e)) return null; // no profile created yet
        throw e;
      }
    },
  });

export function useSessionList(kind: VoiceKind, page = 1, size = 10) {
  return useQuery({
    queryKey: ["sessions", kind, page, size],
    retry,
    placeholderData: keepPreviousData,
    queryFn: async () => {
      const raw = await sessionApi.list(kind, page, size);
      return { items: unwrapList<SessionDto>(raw), total: totalCount(raw) };
    },
  });
}

export function usePlanList(page = 1, size = 10) {
  return useQuery({
    queryKey: ["plans", page, size],
    retry,
    placeholderData: keepPreviousData,
    queryFn: async () => {
      const raw = await planApi.list(page, size);
      return { items: unwrapList<InterviewPlan>(raw), total: totalCount(raw) };
    },
  });
}

export const usePlan = (id: string | undefined) =>
  useQuery({
    queryKey: ["plan", id],
    enabled: !!id,
    retry,
    queryFn: () => planApi.get(id as string),
  });

export const useSession = (kind: VoiceKind, id: string) =>
  useQuery({ queryKey: ["session", kind, id], retry, queryFn: () => sessionApi.get(kind, id) });

/** `poll` re-reads the persisted transcript (an existing GET) while a call is live. */
export const useMessages = (kind: VoiceKind, id: string, poll = false) =>
  useQuery({
    queryKey: ["messages", kind, id],
    retry,
    refetchInterval: poll ? 4000 : false,
    queryFn: () => sessionApi.messages(kind, id),
  });

export const useEvaluation = (sessionId: string) =>
  useQuery({
    queryKey: ["evaluation", sessionId],
    retry,
    queryFn: async () => {
      try {
        return await evaluationApi.get(sessionId);
      } catch (e) {
        if (isNotFound(e)) return null; // not generated yet
        throw e;
      }
    },
  });

/** Pages past the last one are unknown without a total; fall back to "full page => maybe more". */
export const hasNextPage = (
  items: unknown[],
  total: number | undefined,
  page: number,
  size: number,
) => (total !== undefined ? page * size < total : items.length === size);
