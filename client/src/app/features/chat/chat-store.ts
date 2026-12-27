import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ChatApi } from '../../data/chat-api';
import { ChatHub } from '../../data/chat-hub';
import { Session } from '../../core/session';
import { Toasts } from '../../core/toasts';
import { MessageLog } from '../../domain/message-log';
import { uploadErrorMessage } from '../../domain/upload-error';
import { AttachmentInfo, ChatMessage, Conversation, ConversationView } from '../../domain/models';

@Injectable()
export class ChatStore {
  private readonly api = inject(ChatApi);
  private readonly hub = inject(ChatHub);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly destroyRef = inject(DestroyRef);

  private readonly logs = new Map<string, MessageLog>();
  private readonly historyLoaded = new Set<string>();
  private readonly pending: ChatMessage[] = [];

  private catchingUp = false;
  private reloading = false;

  private readonly rows = signal<Conversation[]>([]);
  private readonly online = signal<Set<string>>(new Set());
  private readonly thread = signal<ChatMessage[]>([]);
  private readonly links = signal<Record<string, string>>({});

  readonly directory = signal<string[]>([]);
  readonly selected = signal<string | null>(null);
  readonly loadingThread = signal(false);
  readonly olderCursor = signal<string | null>(null);
  readonly hasOlder = signal(false);
  readonly uploading = signal(false);
  readonly invite = signal<string | null>(null);
  readonly inviteBusy = signal(false);
  readonly error = signal<string | null>(null);

  readonly connection = this.hub.state;
  readonly me = this.session.userName;
  readonly messages = this.thread.asReadonly();
  readonly attachmentUrls = this.links.asReadonly();

  readonly conversations = computed<ConversationView[]>(() => {
    const me = this.session.userName()?.toLowerCase() ?? '';
    const onlineNow = this.online();

    return this.rows()
      .map(row => {
        const other = row.kind === 'direct'
          ? row.members.find(member => member !== me)
          : undefined;

        const isOnline = other !== undefined && onlineNow.has(other);

        return {
          ...row,
          online: isOnline,
          subtitle: row.kind === 'group'
            ? `${row.members.length} members`
            : isOnline ? 'Active now' : 'Offline'
        };
      })
      .sort((a, b) => time(b.sentAt) - time(a.sentAt) || a.title.localeCompare(b.title));
  });

  readonly current = computed<ConversationView | null>(() => {
    const id = this.selected();

    return id ? this.conversations().find(row => row.id === id) ?? null : null;
  });

  readonly totalUnread = computed(() =>
    this.rows().reduce((sum, row) => sum + row.unread, 0));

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

  async select(conversationId: string): Promise<void> {
    this.selected.set(conversationId);
    this.invite.set(null);
    this.loadingThread.set(true);
    this.error.set(null);

    const log = this.logFor(conversationId);

    try {
      if (!this.historyLoaded.has(conversationId)) {
        const page = await firstValueFrom(this.api.history(conversationId, 50, null));

        log.addMany(page.items);
        this.olderCursor.set(page.nextCursor);
        this.hasOlder.set(page.hasMore);
        this.historyLoaded.add(conversationId);
      }
    } catch {
      this.error.set('Could not load this conversation.');
    } finally {
      const snapshot = log.snapshot();

      this.thread.set(snapshot);
      this.resolveLinks(snapshot);
      this.loadingThread.set(false);
    }

    await this.markRead(conversationId);
  }

  async openDirect(userName: string): Promise<void> {
    try {
      const conversation = await firstValueFrom(this.api.openDirect(userName));

      this.upsert(conversation);
      await this.select(conversation.id);
    } catch {
      this.error.set('Could not open that conversation.');
    }
  }

  async createGroup(name: string, members: string[]): Promise<void> {
    try {
      const conversation = await firstValueFrom(this.api.createGroup(name, members));

      this.upsert(conversation);
      await this.select(conversation.id);
    } catch {
      this.error.set('Could not create the group.');
    }
  }

  async addMember(userName: string): Promise<void> {
    const id = this.selected();

    if (!id) return;

    try {
      await firstValueFrom(this.api.addMember(id, userName));
      await this.load();
    } catch {
      this.error.set('Could not add that member.');
    }
  }

  async removeMember(userName: string): Promise<void> {
    const id = this.selected();

    if (!id) return;

    try {
      await firstValueFrom(this.api.removeMember(id, userName));
      await this.load();
    } catch {
      this.error.set('Could not remove that member.');
    }
  }

  async leave(): Promise<void> {
    const id = this.selected();
    const me = this.session.userName();

    if (!id || !me) return;

    try {
      await firstValueFrom(this.api.removeMember(id, me));

      this.logs.delete(id);
      this.selected.set(null);
      this.invite.set(null);
      this.thread.set([]);

      await this.load();
    } catch {
      this.error.set('Could not leave the group.');
    }
  }

  async loadInvite(): Promise<void> {
    const id = this.selected();

    if (!id) return;

    this.inviteBusy.set(true);

    try {
      const result = await firstValueFrom(this.api.createInvite(id));

      this.invite.set(result.token);
    } catch {
      this.error.set('Could not create an invite link.');
    } finally {
      this.inviteBusy.set(false);
    }
  }

  async revokeInvite(): Promise<void> {
    const id = this.selected();

    if (!id) return;

    this.inviteBusy.set(true);

    try {
      await firstValueFrom(this.api.revokeInvite(id));

      this.invite.set(null);
    } catch {
      this.error.set('Could not revoke the invite link.');
    } finally {
      this.inviteBusy.set(false);
    }
  }

  async joinByInvite(token: string): Promise<string | null> {
    try {
      const conversation = await firstValueFrom(this.api.joinInvite(token));

      this.upsert(conversation);

      return conversation.id;
    } catch {
      return null;
    }
  }

  async loadOlder(): Promise<void> {
    const id = this.selected();
    const cursor = this.olderCursor();

    if (!id || !cursor) return;

    const page = await firstValueFrom(this.api.history(id, 50, cursor));
    const log = this.logFor(id);

    log.addMany(page.items);
    this.olderCursor.set(page.nextCursor);
    this.hasOlder.set(page.hasMore);

    const snapshot = log.snapshot();

    this.thread.set(snapshot);
    this.resolveLinks(snapshot);
  }

  async send(text: string, file: File | null = null): Promise<void> {
    const id = this.selected();
    const me = this.session.userName();
    const body = text.trim();

    if (!id || !me) return;
    if (!body && !file) return;

    const clientMessageId = crypto.randomUUID();

    let attachment: AttachmentInfo | null = null;

    if (file) {
      this.uploading.set(true);

      try {
        const ticket = await firstValueFrom(this.api.uploadTicket(id, file));

        await firstValueFrom(this.api.upload(ticket, file));

        attachment = {
          key: ticket.key,
          fileName: file.name,
          contentType: ticket.contentType,
          size: file.size,
          isImage: file.type.startsWith('image/')
        };
      } catch (failure: unknown) {
        this.error.set(uploadErrorMessage(failure));
        this.uploading.set(false);
        return;
      }

      this.uploading.set(false);
    }

    const optimistic: ChatMessage = {
      id: null,
      conversationId: id,
      from: me,
      text: body,
      sentAt: new Date().toISOString(),
      clientMessageId,
      attachment
    };

    const log = this.logFor(id);

    log.add(optimistic);
    this.thread.set(log.snapshot());
    this.touch(optimistic, false);

    try {
      const stored = await this.hub.send(id, body, clientMessageId, attachment);

      log.replace(clientMessageId, stored);

      const snapshot = log.snapshot();

      this.thread.set(snapshot);
      this.touch(stored, false);
      this.resolveLinks(snapshot);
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
          .filter((name): name is string =>
            !!name && name.toLowerCase() !== this.session.userName()?.toLowerCase())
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

    if (!this.logFor(message.conversationId).add(message)) return;

    if (!this.rows().some(row => row.id === message.conversationId)) {
      void this.reload();
      return;
    }

    const fromSomeoneElse = message.from !== me;
    const elsewhere = this.selected() !== message.conversationId;

    this.touch(message, fromSomeoneElse && elsewhere);

    if (fromSomeoneElse && (elsewhere || document.hidden) && !this.catchingUp) {
      const row = this.rows().find(candidate => candidate.id === message.conversationId);

      this.toasts.show({
        conversationId: message.conversationId,
        title: row?.kind === 'group' ? `${message.from} in ${row.title}` : message.from,
        body: message.text
          || (message.attachment?.isImage ? 'Sent a photo'
            : message.attachment ? 'Sent a file' : '')
      });
    }
  }

  private async reload(): Promise<void> {
    if (this.reloading) return;

    this.reloading = true;

    try {
      await this.load();
    } finally {
      this.reloading = false;
    }
  }

  private touch(message: ChatMessage, counts: boolean): void {
    const me = this.session.userName();

    const preview = message.text
      || (message.attachment?.isImage ? 'Photo' : message.attachment ? 'File' : '');

    this.rows.update(rows =>
      rows.map(row =>
        row.id === message.conversationId
          ? {
              ...row,
              lastMessage: preview,
              lastFrom: message.from,
              lastFromMe: message.from === me,
              sentAt: message.sentAt,
              unread: row.unread + (counts ? 1 : 0)
            }
          : row));
  }

  private upsert(conversation: Conversation): void {
    this.rows.update(rows =>
      rows.some(row => row.id === conversation.id)
        ? rows.map(row => (row.id === conversation.id ? { ...row, ...conversation } : row))
        : [...rows, conversation]);
  }

  private resolveLinks(messages: readonly ChatMessage[]): void {
    const known = this.links();

    for (const message of messages) {
      const key = message.attachment?.key;

      if (!key || known[key] || message.id === null) continue;

      firstValueFrom(this.api.attachmentLink(key))
        .then(result => this.links.update(current => ({ ...current, [key]: result.url })))
        .catch(() => undefined);
    }
  }

  private async markRead(conversationId: string): Promise<void> {
    this.rows.update(rows =>
      rows.map(row => (row.id === conversationId ? { ...row, unread: 0 } : row)));

    try {
      await firstValueFrom(this.api.clearUnread(conversationId));
    } catch {
      this.error.set(null);
    }
  }

  private refreshThread(): void {
    const id = this.selected();

    if (!id) return;

    const snapshot = this.logFor(id).snapshot();

    this.thread.set(snapshot);
    this.resolveLinks(snapshot);
  }

  private logFor(conversationId: string): MessageLog {
    let log = this.logs.get(conversationId);

    if (!log) {
      log = new MessageLog();
      this.logs.set(conversationId, log);
    }

    return log;
  }
}

function time(value: string | null): number {
  return value ? Date.parse(value) : 0;
}