import { Injectable, provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of } from 'rxjs';
import { ChatApi } from '../../data/chat-api';
import { ChatHub } from '../../data/chat-hub';
import { Session } from '../../core/session';
import { Toasts } from '../../core/toasts';
import { ChatMessage, Conversation, MessagePage } from '../../domain/models';
import { ChatStore } from './chat-store';

const CONVERSATION = 'c1';

function message(text: string, clientMessageId: string, sentAt: string): ChatMessage {
  return {
    id: 'a'.repeat(24),
    conversationId: CONVERSATION,
    from: 'testes',
    text,
    sentAt,
    clientMessageId,
    attachment: null
  };
}

const ROW: Conversation = {
  id: CONVERSATION,
  kind: 'group',
  title: 'QA sweep',
  members: ['wraith', 'testes'],
  createdBy: 'wraith',
  lastMessage: '',
  lastFrom: '',
  lastFromMe: false,
  sentAt: null,
  unread: 0
};

@Injectable()
class FakeApi {
  historyCalls: string[] = [];
  page: MessagePage = { items: [], nextCursor: null, hasMore: false };
  sincePage: MessagePage = { items: [], nextCursor: null, hasMore: false };

  history(conversationId: string): Observable<MessagePage> {
    this.historyCalls.push(conversationId);
    return of(this.page);
  }

  since(): Observable<MessagePage> {
    return of(this.sincePage);
  }

  conversations(): Observable<Conversation[]> {
    return of([ROW]);
  }

  users(): Observable<unknown[]> {
    return of([]);
  }

  clearUnread(): Observable<unknown> {
    return of(null);
  }

  attachmentLink(): Observable<unknown> {
    return of({ url: '' });
  }
}

@Injectable()
class FakeHub {
  readonly state = signal<'offline' | 'connecting' | 'online'>('online');
  readonly messageReceived$ = new Subject<ChatMessage>();
  readonly userOnline$ = new Subject<string>();
  readonly userOffline$ = new Subject<string>();
  readonly onlineRoster$ = new Subject<string[]>();
  readonly reconnected$ = new Subject<void>();

  start(): Promise<void> {
    return Promise.resolve();
  }

  stop(): Promise<void> {
    return Promise.resolve();
  }
}

@Injectable()
class FakeSession {
  readonly userName = signal<string | null>('wraith');

  private stored: string | null = null;

  cursor(): string | null {
    return this.stored;
  }

  setCursor(value: string | null): void {
    this.stored = value;
  }
}

describe('ChatStore history loading', () => {
  let store: ChatStore;
  let api: FakeApi;
  let hub: FakeHub;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        ChatStore,
        Toasts,
        FakeApi, { provide: ChatApi, useExisting: FakeApi },
        FakeHub, { provide: ChatHub, useExisting: FakeHub },
        FakeSession, { provide: Session, useExisting: FakeSession }
      ]
    });

    api = TestBed.inject(FakeApi);
    hub = TestBed.inject(FakeHub);
    store = TestBed.inject(ChatStore);
  });

  it('loads history the first time a conversation is opened', async () => {
    api.page = {
      items: [message('older', 'h1', '2026-01-01T10:00:00.000Z')],
      nextCursor: null,
      hasMore: false
    };

    await store.select(CONVERSATION);

    expect(api.historyCalls).toEqual([CONVERSATION]);
    expect(store.messages().map(m => m.text)).toEqual(['older']);
  });

  it('does not refetch history when the conversation is reopened', async () => {
    await store.select(CONVERSATION);
    await store.select(CONVERSATION);

    expect(api.historyCalls.length).toBe(1);
  });

  it('still loads history when the catch up seeded the conversation first', async () => {
    api.page = {
      items: [message('older', 'h1', '2026-01-01T10:00:00.000Z')],
      nextCursor: null,
      hasMore: false
    };

    api.sincePage = {
      items: [message('live', 'live-1', '2026-01-01T11:00:00.000Z')],
      nextCursor: null,
      hasMore: false
    };

    await store.bootstrap();
    await store.select(CONVERSATION);

    expect(api.historyCalls).toEqual([CONVERSATION]);
    expect(store.messages().map(m => m.text)).toEqual(['older', 'live']);
  });

  it('still loads history when a live message arrived before the first open', async () => {
    api.page = {
      items: [message('older', 'h1', '2026-01-01T10:00:00.000Z')],
      nextCursor: null,
      hasMore: false
    };

    await store.bootstrap();

    hub.messageReceived$.next(message('live', 'live-1', '2026-01-01T11:00:00.000Z'));

    await store.select(CONVERSATION);

    expect(api.historyCalls).toEqual([CONVERSATION]);
    expect(store.messages().map(m => m.text)).toEqual(['older', 'live']);
  });

  it('does not duplicate a live message that history also returns', async () => {
    const shared = message('live', 'live-1', '2026-01-01T11:00:00.000Z');

    api.page = { items: [shared], nextCursor: null, hasMore: false };

    await store.bootstrap();

    hub.messageReceived$.next(shared);

    await store.select(CONVERSATION);

    expect(store.messages().filter(m => m.clientMessageId === 'live-1').length).toBe(1);
  });

  it('records the older cursor so earlier messages can still be paged in', async () => {
    api.page = {
      items: [message('older', 'h1', '2026-01-01T10:00:00.000Z')],
      nextCursor: 'cursor-1',
      hasMore: true
    };

    api.sincePage = {
      items: [message('live', 'live-1', '2026-01-01T11:00:00.000Z')],
      nextCursor: null,
      hasMore: false
    };

    await store.bootstrap();
    await store.select(CONVERSATION);

    expect(store.olderCursor()).toBe('cursor-1');
    expect(store.hasOlder()).toBe(true);
  });
});
