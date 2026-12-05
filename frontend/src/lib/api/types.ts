/**
 * DTO shapes taken from the CoachInterv frontend handoff.
 * Fields the handoff does not spell out are optional and read defensively.
 */

export interface Skill {
  id?: string;
  name: string;
}
export interface Project {
  id?: string;
  name: string;
  description: string;
  technologies: string[];
}

export interface CandidateProfile {
  professionalTitle: string | null;
  currentRole: string | null;
  professionalSummary: string | null;
  yearsOfExperience: number | null;
  targetRole: string | null;
  careerGoals: string | null;
  isConfirmed: boolean;
  skills: Skill[];
  projects: Project[];
}

export interface ProfileInput {
  professionalTitle: string;
  currentRole: string;
  professionalSummary: string;
  yearsOfExperience: number;
  targetRole: string;
  careerGoals: string;
  skills: string[];
  projects: { name: string; description: string; technologies: string[] }[];
}

/** Backend state for a Discovery or Interview session (extra fields tolerated). */
export interface SessionDto {
  id: string;
  status?: string | number;
  createdAtUtc?: string;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  expiresAtUtc?: string | null;
  interviewPlanId?: string;
  [key: string]: unknown;
}

export interface MessageDto {
  id: string;
  role: string | number;
  content?: string;
  text?: string;
  action?: string | number | null;
  topicId?: string | null;
  replyToMessageId?: string | null;
  createdAtUtc?: string;
  [key: string]: unknown;
}

export interface PlanTopic {
  id: string;
  name: string;
  description?: string;
  objective?: string;
  sequence: number;
  expectedProficiencyLevel?: string | number;
}

export interface InterviewPlan {
  id: string;
  title?: string;
  targetRole?: string;
  durationMinutes?: number;
  createdAtUtc?: string;
  topics?: PlanTopic[];
  [key: string]: unknown;
}

export interface VoiceToken {
  serverUrl: string;
  token: string;
  roomName: string;
  participantIdentity: string;
  expiresAtUtc: string;
}

export type VoiceKind = "discovery" | "interview";
