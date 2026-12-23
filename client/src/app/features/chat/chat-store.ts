import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ChatApi } from '../../data/chat-api';
import { ChatHub } from '../../data/chat-hub';
import { Session } from '../../core/session';
import { MessageLog } from '../../domain/message-log';
import { ChatMessage, Conversation, ConversationDto } from '../../domain/models';

@Injectable()
export class ChatStore {
  private readonly api = inject(ChatApi);
  private readonly hub = inject(ChatHub);
  private readonly session = inject(Session);
  private readonly destroyRef = inject(DestroyRef);

  private readonly logs = new Map<string, MessageLog>();
  private readonly pending: ChatMessage[] = [];

  private catchingUp = false;

  private readonly rows = signal<ConversationDto[]>([]);
  private readonly online = signal<Set<string>>(new Set());
  private readonly thread = signal<ChatMessage[]>([]);

  readonly directory = signal<string[]>([]);
  readonly selected = signal<string | null>(null);
  readonly loadingThread = signal(false);
  readonly olderCursor = signal<string | null>(null);
  readonly hasOlder = signal(false);
  readonly error = signal<string | null>(null);

  readonly connection = this.hub.state;
  readonly me = this.session.userName;
  readonly messages = this.thread.asReadonly();

  readonly conversations = computed<Conversation[]>(() => {
    const onlineNow = this.online();

    return this.rows()
      .map(row => ({ ...row, online: onlineNow.has(row.userName) }))
      .sort((a, b) => Date.parse(b.sentAt) - Date.parse(a.sentAt));
  });

  readonly totalUnread = computed(() =>
    this.conversations().reduce((sum, row) => sum + row.unread, 0));

  async bootstrap(): Promise<void> {
    this.hub.messageReceived$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(message => this.onMessage(message));

    this.hub.onlineRoster$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(users => this.online.set(new Set(users)));

    this.hub.userOnline$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user => this.online.update(set => new Set(set).add(user)));

    this.hub.userOffline$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user =>
        this.online.update(set => {
          const next = new Set(set);
          next.delete(user);
          return next;
        }));

    this.hub.reconnected$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => void this.catchUp());

    await this.load();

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

  async openWith(userName: string): Promise<void> {
    if (!this.rows().some(row => row.userName === userName)) {
      this.rows.update(rows => [...rows, {
        userName,
        lastMessage: '',
        lastFromMe: false,
        sentAt: new Date().toISOString(),
        unread: 0
      }]);
    }

    await this.select(userName);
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
    this.touch(recipient, optimistic, false);

    try {
      const stored = await this.hub.send(recipient, body, clientMessageId);

      log.replace(clientMessageId, stored);
      this.thread.set(log.snapshot());
      this.touch(recipient, stored, false);
    } catch {
      this.error.set('Message could not be sent.');
    }
  }

  private async load(): Promise<void> {
    try {
      const [rows, users] = await Promise.all([
        firstValueFrom(this.api.conversations()),
        firstValueFrom(this.api.users())
      ]);

      this.rows.set(rows);

      this.directory.set(
        users
          .map(user => user.userName)
          .filter((name): name is string => !!name && name !== this.session.userName())
          .sort((a, b) => a.localeCompare(b)));
    } catch {
      this.error.set('Could not load your conversations.');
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

    const counts = message.from !== me && this.selected() !== other;

    this.touch(other, message, counts);
  }

  private touch(partner: string, message: ChatMessage, counts: boolean): void {
    const me = this.session.userName();

    this.rows.update(rows => {
      const existing = rows.find(row => row.userName === partner);

      const updated: ConversationDto = {
        userName: partner,
        lastMessage: message.text,
        lastFromMe: message.from === me,
        sentAt: message.sentAt,
        unread: (existing?.unread ?? 0) + (counts ? 1 : 0)
      };

      return existing
        ? rows.map(row => (row.userName === partner ? updated : row))
        : [...rows, updated];
    });
  }

  private async markRead(userName: string): Promise<void> {
    this.rows.update(rows =>
      rows.map(row => (row.userName === userName ? { ...row, unread: 0 } : row)));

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