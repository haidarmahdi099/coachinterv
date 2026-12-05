import { useEffect, useRef } from "react";

import { Badge } from "@/components/ui/badge";
import { actionLabel, formatDate, messageRole, messageText } from "@/lib/format";
import type { MessageDto } from "@/lib/api/types";
import { cn } from "@/lib/utils";

interface Props {
  messages: MessageDto[];
  /** topicId -> topic name, for interview transcripts. */
  topics?: Map<string, string>;
  stickToBottom?: boolean;
}

const snippet = (s: string) => (s.length > 90 ? `${s.slice(0, 90)}…` : s);

export function Transcript({ messages, topics, stickToBottom }: Props) {
  const end = useRef<HTMLDivElement | null>(null);
  const byId = new Map(messages.map((m) => [m.id, m]));

  useEffect(() => {
    if (stickToBottom) end.current?.scrollIntoView({ behavior: "smooth", block: "end" });
  }, [messages.length, stickToBottom]);

  return (
    <ol className="space-y-4" aria-label="Transcript">
      {messages.map((m) => {
        const mine = messageRole(m) === "candidate";
        const action = actionLabel(m.action);
        const topic = m.topicId ? topics?.get(m.topicId) : undefined;
        const parent = m.replyToMessageId ? byId.get(m.replyToMessageId) : undefined;
        return (
          <li key={m.id} className={cn("flex flex-col", mine ? "items-end" : "items-start")}>
            <div className="mb-1 flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
              <span className="font-medium">{mine ? "You" : "Interviewer"}</span>
              {action && <Badge variant="secondary">{action}</Badge>}
              {topic && <Badge variant="outline">{topic}</Badge>}
              <time>{formatDate(m.createdAtUtc)}</time>
            </div>
            <div
              className={cn(
                "max-w-[85%] rounded-2xl px-4 py-3 text-sm leading-relaxed",
                mine ? "rounded-tr-sm bg-primary/15" : "rounded-tl-sm bg-secondary",
              )}
            >
              {parent && (
                <p className="mb-2 border-l-2 border-primary/50 pl-2 text-xs text-muted-foreground">
                  Replying to: {snippet(messageText(parent))}
                </p>
              )}
              {messageText(m)}
            </div>
          </li>
        );
      })}
      <div ref={end} />
    </ol>
  );
}
