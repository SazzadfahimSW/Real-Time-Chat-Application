import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
import { avatarBackground, initial } from '../../domain/avatar';
import { ChatStore } from './chat-store';
import { ConversationList } from './components/conversation-list';
import { CreateGroup } from './components/create-group';
import { MessageComposer } from './components/message-composer';
import { MessageThread } from './components/message-thread';
import { UserDirectory } from './components/user-directory';

@Component({
  selector: 'app-chat',
  imports: [ConversationList, MessageThread, MessageComposer, UserDirectory, CreateGroup],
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
  protected readonly groupOpen = signal(false);

  protected readonly connectionLabel = computed(() => {
    switch (this.store.connection()) {
      case 'online': return 'Connected';
      case 'connecting': return 'Connecting';
      case 'reconnecting': return 'Reconnecting';
      default: return 'Offline';
    }
  });

  ngOnInit(): void {
    void this.store.bootstrap();
  }

  ngOnDestroy(): void {
    void this.store.teardown();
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
    void this.store.teardown();
    this.session.clear();
    void this.router.navigate(['/sign-in']);
  }
}