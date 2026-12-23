import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
import { avatarBackground, initial } from '../../domain/avatar';
import { ChatStore } from './chat-store';
import { ConversationList } from './components/conversation-list';
import { MessageComposer } from './components/message-composer';
import { MessageThread } from './components/message-thread';
import { UserDirectory } from './components/user-directory';

@Component({
  selector: 'app-chat',
  imports: [ConversationList, MessageThread, MessageComposer, UserDirectory],
  providers: [ChatStore],
  templateUrl: './chat.html',
  host: { class: 'block h-screen' }
})
export class Chat implements OnInit, OnDestroy {
  protected readonly store = inject(ChatStore);

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly background = avatarBackground;
  protected readonly initial = initial;
  protected readonly directoryOpen = signal(false);

  protected readonly partner = computed(() => {
    const name = this.store.selected();

    if (!name) return null;

    return this.store.conversations().find(row => row.userName === name)
      ?? { userName: name, lastMessage: '', lastFromMe: false, sentAt: '', unread: 0, online: false };
  });

  protected readonly connectionLabel = computed(() => {
    switch (this.store.connection()) {
      case 'online': return 'Connected';
      case 'connecting': return 'Connecting';
      case 'reconnecting': return 'Reconnecting';
      default: return 'Offline';
    }
  });

  protected readonly presenceClass = computed(() => {
    switch (this.store.connection()) {
      case 'online': return 'bg-ok';
      case 'offline': return 'bg-bad';
      default: return 'bg-warn';
    }
  });

  ngOnInit(): void {
    void this.store.bootstrap();
  }

  ngOnDestroy(): void {
    void this.store.teardown();
  }

  protected async startWith(userName: string): Promise<void> {
    this.directoryOpen.set(false);
    await this.store.openWith(userName);
  }

  protected signOut(): void {
    void this.store.teardown();
    this.session.clear();
    void this.router.navigate(['/sign-in']);
  }
}