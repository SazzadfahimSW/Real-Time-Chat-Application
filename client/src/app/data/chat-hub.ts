import { Injectable, inject, signal } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  IRetryPolicy,
  LogLevel,
  RetryContext
} from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { HUB_URL } from '../core/config';
import { Session } from '../core/session';
import { ChatMessage, ConnectionState, AttachmentInfo } from '../domain/models';

class BackoffPolicy implements IRetryPolicy {
  nextRetryDelayInMilliseconds(context: RetryContext): number {
    const steps = [0, 2000, 5000, 10000, 20000];

    return context.previousRetryCount < steps.length
      ? steps[context.previousRetryCount]
      : 30000;
  }
}

@Injectable({ providedIn: 'root' })
export class ChatHub {
  private readonly session = inject(Session);

  private connection: HubConnection | null = null;

  readonly state = signal<ConnectionState>('offline');

  private readonly messageReceived = new Subject<ChatMessage>();
  private readonly userOnline = new Subject<string>();
  private readonly userOffline = new Subject<string>();
  private readonly onlineRoster = new Subject<string[]>();
  private readonly reconnected = new Subject<void>();

  readonly messageReceived$ = this.messageReceived.asObservable();
  readonly userOnline$ = this.userOnline.asObservable();
  readonly userOffline$ = this.userOffline.asObservable();
  readonly onlineRoster$ = this.onlineRoster.asObservable();
  readonly reconnected$ = this.reconnected.asObservable();

  async start(): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) return;

    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, { accessTokenFactory: () => this.session.token() ?? '' })
      .withAutomaticReconnect(new BackoffPolicy())
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('ReceiveMessage', (message: ChatMessage) =>
      this.messageReceived.next(message));

    connection.on('OnlineUsers', (users: string[]) =>
      this.onlineRoster.next(users.map(user => user.toLowerCase())));

    connection.on('UserOnline', (user: string) => this.userOnline.next(user.toLowerCase()));
    connection.on('UserOffline', (user: string) => this.userOffline.next(user.toLowerCase()));

    connection.onreconnecting(() => this.state.set('reconnecting'));

    connection.onreconnected(() => {
      this.state.set('online');
      this.reconnected.next();
    });

    connection.onclose(() => this.state.set('offline'));

    this.connection = connection;
    this.state.set('connecting');

    await connection.start();

    this.state.set('online');
  }

  async stop(): Promise<void> {
    const connection = this.connection;

    this.connection = null;
    this.state.set('offline');

    await connection?.stop();
  }

 async send(
  conversationId: string,
  text: string,
  clientMessageId: string,
  attachment: AttachmentInfo | null
): Promise<ChatMessage> {
  if (this.connection?.state !== HubConnectionState.Connected) {
    throw new Error('Not connected');
  }

  return this.connection.invoke<ChatMessage>(
    'Send', conversationId, text, clientMessageId, attachment);
}
}