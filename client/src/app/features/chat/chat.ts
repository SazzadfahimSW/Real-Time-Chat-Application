import { Component, OnDestroy, OnInit, computed, effect, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
import { Toasts } from '../../core/toasts';
import { avatarBackground, initial } from '../../domain/avatar';
import { ChatStore } from './chat-store';
import { ConversationList } from './components/conversation-list';
import { CreateGroup } from './components/create-group';
import { GroupPanel } from './components/group-panel';
import { MessageComposer } from './components/message-composer';
import { MessageThread } from './components/message-thread';
import { ToastHost } from './components/toast-host';
import { UserDirectory } from './components/user-directory';

@Component({
  selector: 'app-chat',
  imports: [
    ConversationList, MessageThread, MessageComposer,
    UserDirectory, CreateGroup, GroupPanel, ToastHost
  ],
  providers: [ChatStore],
  templateUrl: './chat.html',
  host: { class: 'block h-screen' }
})
export class Chat implements OnInit, OnDestroy {
  protected readonly store = inject(ChatStore);
  protected readonly toasts = inject(Toasts);

  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly title = inject(Title);

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly directoryOpen = signal(false);
  protected readonly groupOpen = signal(false);
  protected readonly panelOpen = signal(false);

  protected readonly connectionLabel = computed(() => {
    switch (this.store.connection()) {
      case 'online': return 'Connected';
      case 'connecting': return 'Connecting';
      case 'reconnecting': return 'Reconnecting';
      default: return 'Offline';
    }
  });

  constructor() {
    effect(() => {
      const unread = this.store.totalUnread();

      this.title.setTitle(unread > 0 ? `(${unread}) Chat` : 'Chat');
    });
  }

  ngOnInit(): void {
    void this.store.bootstrap();
  }

  ngOnDestroy(): void {
    this.toasts.clear();
    this.title.setTitle('Chat');
    void this.store.teardown();
  }

  protected async openFromToast(conversationId: string): Promise<void> {
    this.toasts.clear();
    await this.store.select(conversationId);
  }

  protected async startDirect(userName: string): Promise<void> {
    this.directoryOpen.set(false);
    await this.store.openDirect(userName);
  }

  protected async startGroup(result: { name: string; members: string[] }): Promise<void> {
    this.groupOpen.set(false);
    await this.store.createGroup(result.name, result.members);
  }

  protected openGroupDialog(): void {
    this.directoryOpen.set(false);
    this.groupOpen.set(true);
  }

  protected signOut(): void {
    this.toasts.clear();
    void this.store.teardown();
    this.session.clear();
    void this.router.navigate(['/sign-in']);
  }
}