import { createFileRoute, Link } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { BadgeCheck, Plus, Trash2, X } from "lucide-react";
import { useEffect, useState, type KeyboardEvent } from "react";
import { toast } from "sonner";

import { ErrorState, ListSkeleton, PageHeader, Spinner } from "@/components/app/bits";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { errorMessage } from "@/lib/api/client";
import { profileApi } from "@/lib/api/services";
import type { CandidateProfile, ProfileInput } from "@/lib/api/types";
import { useProfile } from "@/lib/queries";

export const Route = createFileRoute("/app/profile")({
  head: () => ({ meta: [{ title: "My profile — CoachInterv" }] }),
  component: ProfilePage,
});

interface FormState {
  professionalTitle: string;
  currentRole: string;
  professionalSummary: string;
  yearsOfExperience: string;
  targetRole: string;
  careerGoals: string;
  skills: string[];
  projects: { name: string; description: string; technologies: string }[];
}

const EMPTY: FormState = {
  professionalTitle: "",
  currentRole: "",
  professionalSummary: "",
  yearsOfExperience: "",
  targetRole: "",
  careerGoals: "",
  skills: [],
  projects: [],
};

const fromProfile = (p: CandidateProfile | null | undefined): FormState =>
  !p
    ? EMPTY
    : {
        professionalTitle: p.professionalTitle ?? "",
        currentRole: p.currentRole ?? "",
        professionalSummary: p.professionalSummary ?? "",
        yearsOfExperience:
          p.yearsOfExperience === null || p.yearsOfExperience === undefined
            ? ""
            : String(p.yearsOfExperience),
        targetRole: p.targetRole ?? "",
        careerGoals: p.careerGoals ?? "",
        skills: (p.skills ?? []).map((s) => s.name),
        projects: (p.projects ?? []).map((x) => ({
          name: x.name,
          description: x.description,
          technologies: (x.technologies ?? []).join(", "),
        })),
      };

const toInput = (f: FormState): ProfileInput => ({
  professionalTitle: f.professionalTitle.trim(),
  currentRole: f.currentRole.trim(),
  professionalSummary: f.professionalSummary.trim(),
  yearsOfExperience: Number(f.yearsOfExperience) || 0,
  targetRole: f.targetRole.trim(),
  careerGoals: f.careerGoals.trim(),
  skills: f.skills,
  projects: f.projects
    .filter((p) => p.name.trim())
    .map((p) => ({
      name: p.name.trim(),
      description: p.description.trim(),
      technologies: p.technologies
        .split(",")
        .map((t) => t.trim())
        .filter(Boolean),
    })),
});

function ProfilePage() {
  const qc = useQueryClient();
  const q = useProfile();
  const [form, setForm] = useState<FormState>(EMPTY);
  const [baseline, setBaseline] = useState<string>(JSON.stringify(EMPTY));
  const [skillDraft, setSkillDraft] = useState("");

  useEffect(() => {
    if (q.data === undefined) return;
    const next = fromProfile(q.data);
    setForm(next);
    setBaseline(JSON.stringify(next));
  }, [q.data]);

  const dirty = JSON.stringify(form) !== baseline;
  const set = <K extends keyof FormState>(k: K, v: FormState[K]) =>
    setForm((f) => ({ ...f, [k]: v }));

  const save = useMutation({
    mutationFn: () => profileApi.save(toInput(form)),
    onSuccess: async () => {
      toast.success("Profile saved.");
      await qc.invalidateQueries({ queryKey: ["profile"] });
    },
    onError: (e) => toast.error(errorMessage(e, "Couldn't save your profile.")),
  });
  const confirm = useMutation({
    mutationFn: () => profileApi.confirm(),
    onSuccess: async () => {
      toast.success("Profile confirmed. You can now generate an interview plan.");
      await qc.invalidateQueries({ queryKey: ["profile"] });
    },
    onError: (e) => toast.error(errorMessage(e, "Couldn't confirm your profile.")),
  });

  function addSkill() {
    const parts = skillDraft
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean);
    if (!parts.length) return;
    set("skills", Array.from(new Set([...form.skills, ...parts])));
    setSkillDraft("");
  }
  const onSkillKey = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter" || e.key === ",") {
      e.preventDefault();
      addSkill();
    }
  };

  if (q.isLoading)
    return (
      <>
        <PageHeader title="My profile" />
        <ListSkeleton rows={4} />
      </>
    );
  if (q.isError) return <ErrorState error={q.error} onRetry={() => void q.refetch()} />;

  const confirmed = !!q.data?.isConfirmed;
  const missingTarget = !form.targetRole.trim();

  return (
    <>
      <PageHeader
        title="My profile"
        sub="Built from your Discovery conversation. Review it, fix anything that's off, then confirm it to unlock interview plans."
        actions={
          confirmed && !dirty ? (
            <Badge className="gap-1 bg-primary/15 text-primary">
              <BadgeCheck className="h-3.5 w-3.5" /> Confirmed
            </Badge>
          ) : undefined
        }
      />
      {!q.data && (
        <p className="mb-6 rounded-2xl border border-dashed border-border p-4 text-sm text-muted-foreground">
          No profile yet. Fill this in manually, or{" "}
          <Link to="/app/discovery" className="text-primary hover:underline">
            let the Discovery agent build it from a conversation
          </Link>
          .
        </p>
      )}

      <form
        className="space-y-8"
        onSubmit={(e) => {
          e.preventDefault();
          save.mutate();
        }}
      >
        <div className="grid gap-5 md:grid-cols-2">
          <TextField
            id="professionalTitle"
            label="Professional title"
            value={form.professionalTitle}
            onChange={(v) => set("professionalTitle", v)}
          />
          <TextField
            id="currentRole"
            label="Current role"
            value={form.currentRole}
            onChange={(v) => set("currentRole", v)}
          />
          <TextField
            id="yearsOfExperience"
            label="Years of experience"
            type="number"
            min={0}
            value={form.yearsOfExperience}
            onChange={(v) => set("yearsOfExperience", v)}
          />
          <TextField
            id="targetRole"
            label="Target role"
            value={form.targetRole}
            onChange={(v) => set("targetRole", v)}
            hint="Required to generate an interview plan."
          />
        </div>
        <AreaField
          id="professionalSummary"
          label="Professional summary"
          value={form.professionalSummary}
          onChange={(v) => set("professionalSummary", v)}
        />
        <AreaField
          id="careerGoals"
          label="Career goals"
          value={form.careerGoals}
          onChange={(v) => set("careerGoals", v)}
        />

        <div className="space-y-3">
          <Label htmlFor="skills">Skills</Label>
          <div className="flex gap-2">
            <Input
              id="skills"
              value={skillDraft}
              onChange={(e) => setSkillDraft(e.target.value)}
              onKeyDown={onSkillKey}
              placeholder="Type a skill and press Enter"
            />
            <Button type="button" variant="secondary" onClick={addSkill}>
              <Plus /> Add
            </Button>
          </div>
          <div className="flex flex-wrap gap-2">
            {form.skills.map((s) => (
              <Badge key={s} variant="secondary" className="gap-1 py-1 pl-3">
                {s}
                <button
                  type="button"
                  aria-label={`Remove ${s}`}
                  onClick={() =>
                    set(
                      "skills",
                      form.skills.filter((x) => x !== s),
                    )
                  }
                  className="rounded-full p-0.5 hover:bg-background/40"
                >
                  <X className="h-3 w-3" />
                </button>
              </Badge>
            ))}
            {!form.skills.length && (
              <span className="text-sm text-muted-foreground">No skills added yet.</span>
            )}
          </div>
        </div>

        <div className="space-y-4">
          <div className="flex items-center justify-between">
            <Label>Projects</Label>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() =>
                set("projects", [...form.projects, { name: "", description: "", technologies: "" }])
              }
            >
              <Plus /> Add project
            </Button>
          </div>
          {form.projects.map((p, i) => {
            const patch = (part: Partial<FormState["projects"][number]>) =>
              set(
                "projects",
                form.projects.map((x, j) => (j === i ? { ...x, ...part } : x)),
              );
            return (
              <div key={i} className="space-y-4 rounded-2xl border border-border bg-card/60 p-5">
                <div className="flex items-start gap-3">
                  <div className="flex-1">
                    <TextField
                      id={`p-name-${i}`}
                      label="Project name"
                      value={p.name}
                      onChange={(v) => patch({ name: v })}
                    />
                  </div>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="mt-6"
                    aria-label="Remove project"
                    onClick={() =>
                      set(
                        "projects",
                        form.projects.filter((_, j) => j !== i),
                      )
                    }
                  >
                    <Trash2 />
                  </Button>
                </div>
                <AreaField
                  id={`p-desc-${i}`}
                  label="Description"
                  value={p.description}
                  onChange={(v) => patch({ description: v })}
                  rows={3}
                />
                <TextField
                  id={`p-tech-${i}`}
                  label="Technologies"
                  value={p.technologies}
                  onChange={(v) => patch({ technologies: v })}
                  hint="Comma separated, e.g. React, ASP.NET Core, Docker"
                />
              </div>
            );
          })}
          {!form.projects.length && (
            <p className="text-sm text-muted-foreground">No projects added yet.</p>
          )}
        </div>

        <div className="sticky bottom-4 flex flex-wrap items-center gap-3 rounded-2xl border border-border bg-card/90 p-4 backdrop-blur">
          <Button type="submit" disabled={!dirty || save.isPending}>
            {save.isPending && <Spinner />} Save changes
          </Button>
          <Button
            type="button"
            variant="secondary"
            disabled={dirty || !q.data || confirmed || missingTarget || confirm.isPending}
            onClick={() => confirm.mutate()}
          >
            {confirm.isPending && <Spinner />} Confirm profile
          </Button>
          <span className="text-xs text-muted-foreground">
            {dirty
              ? "Save your changes before confirming."
              : confirmed
                ? "Confirmed. Editing may require re-confirming."
                : missingTarget
                  ? "Add a target role to confirm."
                  : "Confirm when everything looks right."}
          </span>
        </div>
      </form>
    </>
  );
}

function TextField({
  id,
  label,
  value,
  onChange,
  hint,
  ...rest
}: {
  id: string;
  label: string;
  value: string;
  onChange: (v: string) => void;
  hint?: string;
  type?: string;
  min?: number;
}) {
  return (
    <div className="space-y-2">
      <Label htmlFor={id}>{label}</Label>
      <Input id={id} value={value} onChange={(e) => onChange(e.target.value)} {...rest} />
      {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
    </div>
  );
}

function AreaField({
  id,
  label,
  value,
  onChange,
  rows = 4,
}: {
  id: string;
  label: string;
  value: string;
  onChange: (v: string) => void;
  rows?: number;
}) {
  return (
    <div className="space-y-2">
      <Label htmlFor={id}>{label}</Label>
      <Textarea id={id} rows={rows} value={value} onChange={(e) => onChange(e.target.value)} />
    </div>
  );
}
