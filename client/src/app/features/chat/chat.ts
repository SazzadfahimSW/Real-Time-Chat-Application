import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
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

  protected connectionLabel(): string {
    switch (this.store.connection()) {
      case 'online': return 'Connected';
      case 'connecting': return 'Connecting';
      case 'reconnecting': return 'Reconnecting';
      default: return 'Offline';
    }
  }
}