import { Component, OnDestroy, OnInit, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
import { avatarBackground, initial } from '../../domain/avatar';
import { ChatStore } from './chat-store';
import { ConversationList } from './components/conversation-list';
import { MessageComposer } from './components/message-composer';
import { MessageThread } from './components/message-thread';

@Component({
  selector: 'app-chat',
  imports: [ConversationList, MessageThread, MessageComposer],
  providers: [ChatStore],
  templateUrl: './chat.html',
  styleUrl: './chat.css'
})
export class Chat implements OnInit, OnDestroy {
  protected readonly store = inject(ChatStore);

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly partner = computed(() => {
    const name = this.store.selected();

    if (!name) return null;

    return this.store.contacts().find(contact => contact.userName === name)
      ?? { userName: name, online: false, unread: 0 };
  });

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

  protected signOut(): void {
    void this.store.teardown();
    this.session.clear();
    void this.router.navigate(['/sign-in']);
  }
}