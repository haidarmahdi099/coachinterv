import { Link, createFileRoute } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { useAuth } from "@/lib/auth";
import {
  Mic,
  Sparkles,
  LayoutDashboard,
  LineChart,
  Brain,
  ShieldCheck,
  FileText,
  Target,
  GraduationCap,
  Gauge,
  Radio,
  MessageSquareText,
  ArrowRight,
  Check,
  Menu,
  X,
  Play,
} from "lucide-react";

const TITLE = "CoachInterv — AI Voice Interview Coach";
const DESC =
  "Speak naturally with an AI interviewer. Get a personalized interview, take it live by voice, and receive structured feedback.";

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: TITLE },
      { name: "description", content: DESC },
      { property: "og:title", content: TITLE },
      { property: "og:description", content: DESC },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: Index,
});

function useReveal() {
  useEffect(() => {
    const els = document.querySelectorAll(".reveal");
    const io = new IntersectionObserver(
      (entries) =>
        entries.forEach((e) => {
          if (e.isIntersecting) {
            e.target.classList.add("is-visible");
            io.unobserve(e.target);
          }
        }),
      { threshold: 0.15 },
    );
    els.forEach((el) => io.observe(el));
    return () => io.disconnect();
  }, []);
}

const NAV = [
  ["How it works", "#how"],
  ["Agents", "#agents"],
  ["Features", "#features"],
  ["Trust", "#trust"],
] as const;

function Wave({ bars = 32, className = "" }: { bars?: number; className?: string }) {
  return (
    <div className={`flex h-16 items-center gap-1 ${className}`} aria-hidden>
      {Array.from({ length: bars }).map((_, i) => (
        <span
          key={i}
          className="wave-bar w-1 rounded-full bg-gradient-brand"
          style={{ height: `${30 + ((i * 37) % 70)}%`, animationDelay: `${(i % 8) * 0.12}s` }}
        />
      ))}
    </div>
  );
}

function Header() {
  const { isAuthenticated } = useAuth();
  const [open, setOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  useEffect(() => {
    const on = () => setScrolled(window.scrollY > 20);
    on();
    window.addEventListener("scroll", on, { passive: true });
    return () => window.removeEventListener("scroll", on);
  }, []);
  return (
    <header
      className={`fixed inset-x-0 top-0 z-50 transition-all ${scrolled ? "glass border-x-0 border-t-0" : ""}`}
    >
      <div className="mx-auto flex max-w-7xl items-center justify-between px-5 py-4">
        <a href="#top" className="flex items-center gap-2 font-display text-lg font-bold">
          <span className="grid h-9 w-9 place-items-center rounded-xl bg-gradient-brand text-primary-foreground">
            <Mic className="h-5 w-5" />
          </span>
          CoachInterv
        </a>
        <nav className="hidden items-center gap-8 md:flex">
          {NAV.map(([l, h]) => (
            <a
              key={h}
              href={h}
              className="text-sm text-muted-foreground transition-colors hover:text-foreground"
            >
              {l}
            </a>
          ))}
        </nav>
        <div className="hidden items-center gap-3 md:flex">
          {isAuthenticated ? null : (
            <Link
              to="/login"
              className="text-sm text-muted-foreground transition-colors hover:text-foreground"
            >
              Sign in
            </Link>
          )}
          <Link
            to={isAuthenticated ? "/app" : "/register"}
            className="inline-flex items-center gap-2 rounded-full bg-primary px-5 py-2.5 text-sm font-semibold text-primary-foreground transition hover:shadow-glow"
          >
            {isAuthenticated ? "Open dashboard" : "Start practicing"}{" "}
            <ArrowRight className="h-4 w-4" />
          </Link>
        </div>
        <button className="md:hidden" onClick={() => setOpen(!open)} aria-label="Toggle menu">
          {open ? <X /> : <Menu />}
        </button>
      </div>
      {open && (
        <div className="glass mx-4 mb-4 rounded-2xl p-4 md:hidden">
          {NAV.map(([l, h]) => (
            <a
              key={h}
              href={h}
              onClick={() => setOpen(false)}
              className="block py-3 text-muted-foreground"
            >
              {l}
            </a>
          ))}
          {!isAuthenticated && (
            <Link
              to="/login"
              onClick={() => setOpen(false)}
              className="block py-3 text-muted-foreground"
            >
              Sign in
            </Link>
          )}
          <Link
            to={isAuthenticated ? "/app" : "/register"}
            onClick={() => setOpen(false)}
            className="mt-2 block rounded-full bg-primary py-3 text-center font-semibold text-primary-foreground"
          >
            {isAuthenticated ? "Open dashboard" : "Start practicing"}
          </Link>
        </div>
      )}
    </header>
  );
}

function Hero() {
  const { isAuthenticated } = useAuth();
  return (
    <section id="top" className="relative overflow-hidden pt-36 pb-24 md:pt-44">
      <div className="grid-bg absolute inset-0" />
      <div className="animate-blob absolute -top-20 left-1/4 h-96 w-96 rounded-full bg-primary/20 blur-3xl" />
      <div
        className="animate-blob absolute top-40 right-10 h-80 w-80 rounded-full bg-accent/20 blur-3xl"
        style={{ animationDelay: "-5s" }}
      />
      <div className="relative mx-auto grid max-w-7xl items-center gap-16 px-5 lg:grid-cols-2">
        <div className="reveal">
          <span className="glass inline-flex items-center gap-2 rounded-full px-4 py-1.5 text-xs font-medium text-muted-foreground">
            <span className="h-2 w-2 rounded-full bg-primary" /> Real-time voice AI interview coach
          </span>
          <h1 className="mt-6 text-4xl font-bold leading-[1.05] tracking-tight sm:text-5xl lg:text-7xl">
            Talk your way to <span className="text-gradient">interview-ready.</span>
          </h1>
          <p className="mt-6 max-w-xl text-lg text-muted-foreground">
            No setup forms. Just speak. CoachInterv learns your background through conversation,
            builds a personalized technical interview, runs it live by voice, and gives you feedback
            you can act on.
          </p>
          <div className="mt-10 flex flex-col gap-3 sm:flex-row">
            <Link
              to={isAuthenticated ? "/app" : "/register"}
              className="inline-flex items-center justify-center gap-2 rounded-full bg-primary px-7 py-4 font-semibold text-primary-foreground shadow-glow transition hover:scale-[1.03]"
            >
              <Mic className="h-5 w-5" />{" "}
              {isAuthenticated ? "Go to your dashboard" : "Start your first interview"}
            </Link>
            <a
              href="#how"
              className="glass inline-flex items-center justify-center gap-2 rounded-full px-7 py-4 font-semibold transition hover:bg-secondary"
            >
              <Play className="h-4 w-4" /> See how it works
            </a>
          </div>
          <div className="mt-10 flex flex-wrap gap-x-8 gap-y-3 text-sm text-muted-foreground">
            {["Voice-first", "Fully personalized", "Adaptive difficulty"].map((t) => (
              <span key={t} className="flex items-center gap-2">
                <Check className="h-4 w-4 text-primary" />
                {t}
              </span>
            ))}
          </div>
        </div>
        <div className="reveal relative" style={{ transitionDelay: "150ms" }}>
          <SessionMock />
        </div>
      </div>
    </section>
  );
}

function SessionMock() {
  return (
    <div className="animate-float relative">
      <div className="glass rounded-3xl p-6 shadow-glow">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="relative grid h-12 w-12 place-items-center">
              <span className="pulse-ring absolute inset-0 rounded-full bg-primary/40" />
              <span className="relative grid h-12 w-12 place-items-center rounded-full bg-gradient-brand text-primary-foreground">
                <Brain className="h-6 w-6" />
              </span>
            </div>
            <div>
              <p className="font-semibold">Technical Interviewer</p>
              <p className="text-xs text-muted-foreground">Senior React Engineer · Round 2</p>
            </div>
          </div>
          <span className="flex items-center gap-2 rounded-full bg-destructive/15 px-3 py-1 text-xs font-medium text-destructive">
            <span className="h-2 w-2 animate-pulse rounded-full bg-destructive" /> LIVE 12:48
          </span>
        </div>
        <Wave className="my-6 justify-center" bars={40} />
        <div className="space-y-3 text-sm">
          <div className="rounded-2xl rounded-tl-sm bg-secondary p-4">
            "You mentioned migrating to server components. How did you decide what stays on the
            client?"
          </div>
          <div className="ml-8 rounded-2xl rounded-tr-sm bg-primary/15 p-4 text-foreground">
            "We kept anything interactive — forms, the editor — client-side, and moved data
            fetching…"
          </div>
        </div>
      </div>
      <div className="glass absolute -bottom-8 -left-4 hidden rounded-2xl p-4 sm:block">
        <p className="text-xs text-muted-foreground">Problem solving</p>
        <p className="font-display text-2xl font-bold text-gradient">8.6 / 10</p>
      </div>
      <div className="glass absolute -top-6 -right-4 hidden items-center gap-2 rounded-2xl px-4 py-3 text-sm sm:flex">
        <Gauge className="h-4 w-4 text-primary" /> Difficulty adapting ↑
      </div>
    </div>
  );
}

const STEPS = [
  {
    icon: Mic,
    t: "Discover",
    d: "Chat with the Discovery Agent about your experience, projects, skills and the technologies you use.",
  },
  {
    icon: Sparkles,
    t: "Create",
    d: "Your answers become a structured profile and a personalized interview plan saved to your dashboard.",
  },
  {
    icon: Radio,
    t: "Start",
    d: "Pick your interview whenever you're ready and jump into a live voice session with the AI interviewer.",
  },
  {
    icon: LineChart,
    t: "Evaluate",
    d: "Get a full transcript, scored evaluation, strengths, gaps and learning recommendations.",
  },
];

function How() {
  return (
    <section id="how" className="relative py-28">
      <div className="mx-auto max-w-7xl px-5">
        <SectionHead
          kicker="How it works"
          title="Four steps from hello to hired."
          sub="A natural conversation replaces the questionnaire. Retake any interview as many times as you like."
        />
        <div className="relative mt-16 grid gap-6 md:grid-cols-2 lg:grid-cols-4">
          <div className="absolute top-10 right-12 left-12 hidden h-px bg-gradient-brand opacity-40 lg:block" />
          {STEPS.map((s, i) => (
            <div
              key={s.t}
              className="reveal group glass relative rounded-3xl p-7 transition hover:-translate-y-2 hover:shadow-glow"
              style={{ transitionDelay: `${i * 100}ms` }}
            >
              <div className="relative grid h-14 w-14 place-items-center rounded-2xl bg-gradient-brand text-primary-foreground transition group-hover:rotate-6">
                <s.icon className="h-6 w-6" />
              </div>
              <p className="mt-6 text-xs font-semibold tracking-widest text-primary">
                STEP 0{i + 1}
              </p>
              <h3 className="mt-2 text-2xl font-bold">{s.t}</h3>
              <p className="mt-3 text-muted-foreground">{s.d}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function SectionHead({ kicker, title, sub }: { kicker: string; title: string; sub: string }) {
  return (
    <div className="reveal mx-auto max-w-2xl text-center">
      <p className="text-sm font-semibold tracking-widest text-primary uppercase">{kicker}</p>
      <h2 className="mt-4 text-3xl font-bold tracking-tight sm:text-5xl">{title}</h2>
      <p className="mt-5 text-lg text-muted-foreground">{sub}</p>
    </div>
  );
}

function Agents() {
  const a = [
    {
      icon: MessageSquareText,
      name: "Discovery Agent",
      tag: "Gets to know you",
      items: [
        "Asks about experience, projects and skills",
        "Clarifies anything missing or vague",
        "Builds your structured candidate profile",
        "Wraps up once it has enough for a great plan",
      ],
    },
    {
      icon: Brain,
      name: "Technical Interview Agent",
      tag: "Puts you to the test",
      items: [
        "Runs your personalized interview plan",
        "Asks sharp, relevant follow-ups",
        "Adjusts difficulty to your answers",
        "Explores how you reason, not just what you know",
      ],
    },
  ];
  return (
    <section id="agents" className="py-28">
      <div className="mx-auto max-w-7xl px-5">
        <SectionHead
          kicker="Two AI agents"
          title="One learns you. One challenges you."
          sub="Separate conversations, separate goals — so your practice interview is never just small talk."
        />
        <div className="mt-16 grid gap-6 lg:grid-cols-2">
          {a.map((x, i) => (
            <div
              key={x.name}
              className="reveal relative overflow-hidden rounded-3xl border border-border bg-card p-8 md:p-10"
              style={{ transitionDelay: `${i * 120}ms` }}
            >
              <div className="absolute -top-24 -right-24 h-64 w-64 rounded-full bg-gradient-brand opacity-20 blur-3xl" />
              <div className="relative">
                <div className="flex items-center gap-4">
                  <span className="grid h-14 w-14 place-items-center rounded-2xl bg-secondary text-primary">
                    <x.icon className="h-7 w-7" />
                  </span>
                  <div>
                    <h3 className="text-2xl font-bold">{x.name}</h3>
                    <p className="text-sm text-muted-foreground">{x.tag}</p>
                  </div>
                </div>
                <Wave bars={24} className="my-6 h-10 opacity-70" />
                <ul className="space-y-4">
                  {x.items.map((it) => (
                    <li key={it} className="flex gap-3">
                      <Check className="mt-0.5 h-5 w-5 shrink-0 text-primary" />
                      <span>{it}</span>
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

const FEATURES = [
  {
    icon: Mic,
    t: "Voice-first discovery",
    d: "No mandatory forms — your profile is built from a natural conversation.",
  },
  {
    icon: Target,
    t: "Personalized plans",
    d: "Topics, competencies and difficulty progression tailored to you.",
  },
  {
    icon: LayoutDashboard,
    t: "Interview dashboard",
    d: "See every interview, its status, and start or review in one click.",
  },
  {
    icon: Gauge,
    t: "Adaptive interviewer",
    d: "Follow-ups and difficulty respond to how you actually answer.",
  },
  {
    icon: FileText,
    t: "Full transcripts",
    d: "Every exchange saved with speaker and timestamp for review.",
  },
  {
    icon: Sparkles,
    t: "Structured evaluation",
    d: "Scores for technical accuracy, problem solving and communication.",
  },
  {
    icon: LineChart,
    t: "Progress analytics",
    d: "Track score trends and skill growth across interviews.",
  },
  {
    icon: GraduationCap,
    t: "Learning paths",
    d: "Practice tasks and topics targeted at your weak spots.",
  },
];

function Features() {
  return (
    <section id="features" className="py-28">
      <div className="mx-auto max-w-7xl px-5">
        <SectionHead
          kicker="Features"
          title="Everything you need to prepare seriously."
          sub="From your first conversation to measurable progress over time."
        />
        <div className="mt-16 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {FEATURES.map((f, i) => (
            <div
              key={f.t}
              className="reveal group rounded-3xl border border-border bg-card/60 p-6 transition hover:border-primary/50 hover:bg-card"
              style={{ transitionDelay: `${(i % 4) * 80}ms` }}
            >
              <f.icon className="h-8 w-8 text-primary transition group-hover:scale-110" />
              <h3 className="mt-5 text-lg font-semibold">{f.t}</h3>
              <p className="mt-2 text-sm text-muted-foreground">{f.d}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function Report() {
  const scores = [
    ["Technical accuracy", 82],
    ["Problem solving", 86],
    ["Communication", 74],
    ["System design", 68],
  ] as const;
  return (
    <section className="py-28">
      <div className="mx-auto grid max-w-7xl items-center gap-16 px-5 lg:grid-cols-2">
        <div className="reveal">
          <p className="text-sm font-semibold tracking-widest text-primary uppercase">
            Actionable feedback
          </p>
          <h2 className="mt-4 text-3xl font-bold tracking-tight sm:text-5xl">
            Know exactly what to work on next.
          </h2>
          <p className="mt-5 text-lg text-muted-foreground">
            After every session you get a clear report: category scores, strengths, areas to improve
            and a focused learning plan.
          </p>
          <ul className="mt-8 space-y-3">
            {[
              "Category-level scoring you can trust",
              "Highlights of your strongest answers",
              "Recommended topics and practice tasks",
            ].map((t) => (
              <li key={t} className="flex gap-3">
                <Check className="h-5 w-5 text-primary" />
                {t}
              </li>
            ))}
          </ul>
        </div>
        <div className="reveal glass rounded-3xl p-8" style={{ transitionDelay: "120ms" }}>
          <div className="flex items-end justify-between">
            <div>
              <p className="text-sm text-muted-foreground">Overall score</p>
              <p className="font-display text-6xl font-bold text-gradient">78</p>
            </div>
            <span className="rounded-full bg-primary/15 px-3 py-1 text-sm text-primary">
              +12 vs last attempt
            </span>
          </div>
          <div className="mt-8 space-y-5">
            {scores.map(([l, v]) => (
              <div key={l}>
                <div className="mb-2 flex justify-between text-sm">
                  <span>{l}</span>
                  <span className="text-muted-foreground">{v}%</span>
                </div>
                <div className="h-2 overflow-hidden rounded-full bg-secondary">
                  <div
                    className="h-full rounded-full bg-gradient-brand"
                    style={{ width: `${v}%` }}
                  />
                </div>
              </div>
            ))}
          </div>
          <div className="mt-8 rounded-2xl bg-secondary p-4 text-sm">
            <p className="font-semibold">Next up</p>
            <p className="mt-1 text-muted-foreground">
              Practice trade-off discussions for caching and scaling in system design.
            </p>
          </div>
        </div>
      </div>
    </section>
  );
}

function Trust() {
  const items = [
    {
      icon: ShieldCheck,
      t: "Your keys stay private",
      d: "AI and audio credentials live only on trusted servers; your browser gets short-lived access only.",
    },
    {
      icon: FileText,
      t: "No raw audio stored",
      d: "We keep transcripts and session details — not recordings of your voice.",
    },
    {
      icon: Check,
      t: "Validated results",
      d: "AI-generated profiles, questions and scores are checked before they're saved.",
    },
  ];
  const tech = [
    "Real-time voice",
    "Low-latency audio",
    "Gemini Live AI",
    "LiveKit WebRTC",
    "Secure sessions",
    "Adaptive questioning",
    "Transcripts",
    "Skill analytics",
  ];
  return (
    <section id="trust" className="py-28">
      <div className="mx-auto max-w-7xl px-5">
        <SectionHead
          kicker="Privacy & trust"
          title="Built with privacy at its core."
          sub="Practice freely knowing your data is handled carefully."
        />
        <div className="mt-16 grid gap-6 md:grid-cols-3">
          {items.map((x, i) => (
            <div
              key={x.t}
              className="reveal rounded-3xl border border-border bg-card p-7"
              style={{ transitionDelay: `${i * 100}ms` }}
            >
              <x.icon className="h-8 w-8 text-primary" />
              <h3 className="mt-5 text-xl font-semibold">{x.t}</h3>
              <p className="mt-2 text-muted-foreground">{x.d}</p>
            </div>
          ))}
        </div>
      </div>
      <div className="mt-20 overflow-hidden border-y border-border py-6">
        <div className="animate-marquee flex w-max gap-12">
          {[...tech, ...tech].map((t, i) => (
            <span
              key={i}
              className="flex items-center gap-3 font-display text-xl text-muted-foreground"
            >
              <Sparkles className="h-4 w-4 text-primary" />
              {t}
            </span>
          ))}
        </div>
      </div>
    </section>
  );
}

function CTA() {
  const { isAuthenticated } = useAuth();
  return (
    <section id="cta" className="py-28">
      <div className="reveal relative mx-5 max-w-5xl overflow-hidden rounded-[2rem] px-6 py-20 text-center lg:mx-auto">
        <div className="absolute inset-0 bg-gradient-brand opacity-90" />
        <div className="grid-bg absolute inset-0 opacity-30" />
        <div className="relative text-primary-foreground">
          <Wave
            bars={28}
            className="mx-auto mb-6 justify-center opacity-60 [&>span]:bg-primary-foreground"
          />
          <h2 className="text-3xl font-bold tracking-tight sm:text-5xl">
            Your next interview starts with a conversation.
          </h2>
          <p className="mx-auto mt-5 max-w-xl text-lg opacity-80">
            Tell CoachInterv about yourself and get a personalized interview in minutes.
          </p>
          <Link
            to={isAuthenticated ? "/app" : "/register"}
            className="mt-10 inline-flex items-center gap-2 rounded-full bg-background px-8 py-4 font-semibold text-foreground transition hover:scale-105"
          >
            <Mic className="h-5 w-5 text-primary" />{" "}
            {isAuthenticated ? "Open dashboard" : "Get started free"}
          </Link>
        </div>
      </div>
    </section>
  );
}

function Footer() {
  return (
    <footer className="border-t border-border py-10">
      <div className="mx-auto flex max-w-7xl flex-col items-center justify-between gap-4 px-5 text-sm text-muted-foreground sm:flex-row">
        <span className="flex items-center gap-2 font-display font-bold text-foreground">
          <Mic className="h-4 w-4 text-primary" /> CoachInterv
        </span>
        <span>© {new Date().getFullYear()} CoachInterv. AI-powered interview coaching.</span>
      </div>
    </footer>
  );
}

function Index() {
  useReveal();
  return (
    <div className="min-h-screen overflow-x-hidden bg-background text-foreground">
      <Header />
      <main>
        <Hero />
        <How />
        <Agents />
        <Features />
        <Report />
        <Trust />
        <CTA />
      </main>
      <Footer />
    </div>
  );
}
