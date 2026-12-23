import { ChatMessage } from './models';

export interface MessageGroup {
  key: string;
  from: string;
  mine: boolean;
  messages: ChatMessage[];
  stamp: string;
  pending: boolean;
}

export interface DaySection {
  key: string;
  label: string;
  groups: MessageGroup[];
}

const GROUP_WINDOW_MS = 5 * 60 * 1000;
const DAY_MS = 86_400_000;

export function groupMessages(
  messages: readonly ChatMessage[],
  me: string | null,
  now: Date
): DaySection[] {
  const sections: DaySection[] = [];

  for (const message of messages) {
    const sentAt = new Date(message.sentAt);
    const key = dayKey(sentAt);

    let section = sections.at(-1);

    if (!section || section.key !== key) {
      section = { key, label: dayLabel(sentAt, now), groups: [] };
      sections.push(section);
    }

    const mine = message.from === me;
    const group = section.groups.at(-1);
    const previous = group?.messages.at(-1);

    const continues =
      group !== undefined &&
      group.from === message.from &&
      previous !== undefined &&
      sentAt.getTime() - Date.parse(previous.sentAt) < GROUP_WINDOW_MS;

    const target = continues
      ? group
      : push(section, { key: message.clientMessageId, from: message.from, mine, messages: [], stamp: '', pending: false });

    target.messages.push(message);
    target.stamp = message.sentAt;
    target.pending = message.id === null;
  }

  return sections;
}

function push(section: DaySection, group: MessageGroup): MessageGroup {
  section.groups.push(group);

  return group;
}

function dayKey(date: Date): string {
  return `${date.getFullYear()}-${date.getMonth()}-${date.getDate()}`;
}

function dayLabel(date: Date, now: Date): string {
  const days = Math.round((midnight(now) - midnight(date)) / DAY_MS);

  if (days === 0) return 'Today';
  if (days === 1) return 'Yesterday';
  if (days < 7) return date.toLocaleDateString(undefined, { weekday: 'long' });

  return date.toLocaleDateString(undefined, {
    day: 'numeric',
    month: 'short',
    year: date.getFullYear() === now.getFullYear() ? undefined : 'numeric'
  });
}

function midnight(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}