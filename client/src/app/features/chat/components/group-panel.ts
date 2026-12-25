import { Component, computed, inject, input, output, signal } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';
import { ConversationView } from '../../../domain/models';
import { ChatStore } from '../chat-store';

@Component({
  selector: 'app-group-panel',
  templateUrl: './group-panel.html'
})
export class GroupPanel {
  readonly room = input.required<ConversationView>();
  readonly directory = input.required<string[]>();
  readonly me = input.required<string | null>();
  readonly dismiss = output<void>();

  protected readonly store = inject(ChatStore);

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly query = signal('');
  protected readonly copied = signal(false);

  protected readonly isOwner = computed(() =>
    this.room().createdBy.toLowerCase() === this.me()?.toLowerCase());

  protected readonly candidates = computed(() => {
    const members = new Set(this.room().members);
    const term = this.query().trim().toLowerCase();

    return this.directory()
      .filter(name => !members.has(name.toLowerCase()))
      .filter(name => !term || name.toLowerCase().includes(term));
  });

  protected readonly inviteUrl = computed(() => {
    const token = this.store.invite();

    return token ? `${location.origin}/join/${token}` : null;
  });

  protected search(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected async copy(): Promise<void> {
    const url = this.inviteUrl();

    if (!url) return;

    try {
      await navigator.clipboard.writeText(url);

      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      this.copied.set(false);
    }
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') this.dismiss.emit();
  }
}