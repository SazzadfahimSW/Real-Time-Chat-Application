import { ChatMessage } from './models';

export class MessageLog {
  private readonly seen = new Set<string>();
  private readonly items: ChatMessage[] = [];

  get size(): number {
    return this.items.length;
  }

  snapshot(): ChatMessage[] {
    return [...this.items];
  }

  has(clientMessageId: string): boolean {
    return this.seen.has(clientMessageId);
  }

  add(message: ChatMessage): boolean {
    if (this.seen.has(message.clientMessageId)) return false;

    this.seen.add(message.clientMessageId);
    this.insert(message);

    return true;
  }

  addMany(messages: readonly ChatMessage[]): ChatMessage[] {
    return messages.filter(message => this.add(message));
  }

  replace(clientMessageId: string, message: ChatMessage): void {
    const index = this.items.findIndex(x => x.clientMessageId === clientMessageId);

    if (index === -1) {
      this.add(message);
      return;
    }

    this.items.splice(index, 1);
    this.insert(message);
  }

  private insert(message: ChatMessage): void {
    let index = this.items.length;

    while (index > 0 && compare(this.items[index - 1], message) > 0) index--;

    this.items.splice(index, 0, message);
  }
}

function compare(a: ChatMessage, b: ChatMessage): number {
  const byTime = Date.parse(a.sentAt) - Date.parse(b.sentAt);

  if (byTime !== 0) return byTime;

  return (a.id ?? '').localeCompare(b.id ?? '');
}