import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChatApi } from '../../data/chat-api';
import { ChatHub } from '../../data/chat-hub';
import { Session } from '../../core/session';
import { conversationIdFor } from '../../domain/conversation';
import { MessageLog } from '../../domain/message-log';
import { ChatMessage, Contact } from '../../domain/models';

@Injectable()
export class ChatStore {
  private readonly api = inject(ChatApi);
  private readonly hub = inject(ChatHub);
  private readonly session = inject(Session);

  private readonly logs = new Map<string, MessageLog>();
  private readonly pending: ChatMessage[] = [];

  private catchingUp = false;

  private readonly people = signal<string[]>([]);
  private readonly online = signal<Set<string>>(new Set());
  private readonly unread = signal<Record<string, number>>({});
  private readonly thread = signal<ChatMessage[]>([]);

  readonly selected = signal<string | null>(null);
  readonly loadingThread = signal(false);
  readonly olderCursor = signal<string | null>(null);
  readonly hasOlder = signal(false);
  readonly error = signal<string | null>(null);

  readonly connection = this.hub.state;
  readonly me = this.session.userName;
  readonly messages = this.thread.asReadonly();

  readonly contacts = computed<Contact[]>(() => {
    const me = this.session.userName();
    const onlineNow = this.online();
    const counts = this.unread();

    return this.people()
      .filter(name => name !== me)
      .map(name => ({
        userName: name,
        online: onlineNow.has(name),
        unread: me ? counts[conversationIdFor(me, name)] ?? 0 : 0
      }))
      .sort((a, b) =>
        Number(b.online) - Number(a.online) || a.userName.localeCompare(b.userName));
  });

  readonly totalUnread = computed(() =>
    this.contacts().reduce((sum, contact) => sum + contact.unread, 0));

  async bootstrap(): Promise<void> {
    this.hub.messageReceived$.subscribe(message => this.onMessage(message));
    this.hub.onlineRoster$.subscribe(users => this.online.set(new Set(users)));

    this.hub.userOnline$.subscribe(user =>
      this.online.update(set => new Set(set).add(user)));

    this.hub.userOffline$.subscribe(user =>
      this.online.update(set => {
        const next = new Set(set);
        next.delete(user);
        return next;
      }));

    this.hub.reconnected$.subscribe(() => void this.catchUp());

    await this.loadDirectory();

    this.catchingUp = true;

    try {
      await this.hub.start();
    } catch {
      this.error.set('Could not connect to the chat server.');
    }

    await this.catchUp();
  }

  async teardown(): Promise<void> {
    await this.hub.stop();
  }

  async select(userName: string): Promise<void> {
    this.selected.set(userName);
    this.loadingThread.set(true);
    this.error.set(null);

    const log = this.logFor(userName);

    try {
      if (log.size === 0) {
        const page = await firstValueFrom(this.api.history(userName, 50, null));

        log.addMany(page.items);
        this.olderCursor.set(page.nextCursor);
        this.hasOlder.set(page.hasMore);
      }
    } catch {
      this.error.set('Could not load this conversation.');
    } finally {
      this.thread.set(log.snapshot());
      this.loadingThread.set(false);
    }

    await this.markRead(userName);
  }

  async loadOlder(): Promise<void> {
    const userName = this.selected();
    const cursor = this.olderCursor();

    if (!userName || !cursor) return;

    const page = await firstValueFrom(this.api.history(userName, 50, cursor));
    const log = this.logFor(userName);

    log.addMany(page.items);
    this.olderCursor.set(page.nextCursor);
    this.hasOlder.set(page.hasMore);
    this.thread.set(log.snapshot());
  }

  async send(text: string): Promise<void> {
    const recipient = this.selected();
    const me = this.session.userName();
    const body = text.trim();

    if (!recipient || !me || !body) return;

    const clientMessageId = crypto.randomUUID();

    const optimistic: ChatMessage = {
      id: null,
      from: me,
      to: recipient,
      text: body,
      sentAt: new Date().toISOString(),
      clientMessageId
    };

    const log = this.logFor(recipient);

    log.add(optimistic);
    this.thread.set(log.snapshot());

    try {
      const stored = await this.hub.send(recipient, body, clientMessageId);

      log.replace(clientMessageId, stored);
      this.thread.set(log.snapshot());
    } catch {
      this.error.set('Message could not be sent.');
    }
  }

  private async loadDirectory(): Promise<void> {
    try {
      const [users, counts] = await Promise.all([
        firstValueFrom(this.api.users()),
        firstValueFrom(this.api.unread())
      ]);

      this.people.set(
        users
          .map(user => user.userName)
          .filter((name): name is string => name !== null && name.length > 0));

      this.unread.set(counts);
    } catch {
      this.error.set('Could not load the user list.');
    }
  }

  private async catchUp(): Promise<void> {
    this.catchingUp = true;

    try {
      let cursor = this.session.cursor();
      let hasMore = true;

      while (hasMore) {
        const page = await firstValueFrom(this.api.since(cursor));

        for (const message of page.items) this.applyMessage(message);

        cursor = page.nextCursor;
        hasMore = page.hasMore;
      }

      this.session.setCursor(cursor);
    } catch {
      this.error.set('Could not catch up on missed messages.');
    } finally {
      this.catchingUp = false;
      this.flushPending();
      this.refreshThread();
    }
  }

  private onMessage(message: ChatMessage): void {
    if (this.catchingUp) {
      this.pending.push(message);
      return;
    }

    this.applyMessage(message);
    this.refreshThread();
  }

  private flushPending(): void {
    while (this.pending.length > 0) this.applyMessage(this.pending.shift()!);
  }

  private applyMessage(message: ChatMessage): void {
    const me = this.session.userName();

    if (!me) return;

    const other = message.from === me ? message.to : message.from;

    if (!this.logFor(other).add(message)) return;

    if (message.from !== me && this.selected() !== other) {
      const key = conversationIdFor(me, other);

      this.unread.update(counts => ({ ...counts, [key]: (counts[key] ?? 0) + 1 }));
    }

    if (!this.people().includes(other)) {
      this.people.update(list => [...list, other]);
    }
  }

  private async markRead(userName: string): Promise<void> {
    const me = this.session.userName();

    if (!me) return;

    const key = conversationIdFor(me, userName);

    this.unread.update(counts => {
      const next = { ...counts };
      delete next[key];
      return next;
    });

    try {
      await firstValueFrom(this.api.clearUnread(userName));
    } catch {
      this.error.set(null);
    }
  }

  private refreshThread(): void {
    const userName = this.selected();

    if (userName) this.thread.set(this.logFor(userName).snapshot());
  }

  private logFor(userName: string): MessageLog {
    let log = this.logs.get(userName);

    if (!log) {
      log = new MessageLog();
      this.logs.set(userName, log);
    }

    return log;
  }
}