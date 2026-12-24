import { DatePipe } from '@angular/common';
import { Component, computed, input, output, signal } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';
import { ConversationView } from '../../../domain/models';

@Component({
  selector: 'app-conversation-list',
  imports: [DatePipe],
  templateUrl: './conversation-list.html',
  host: { class: 'flex min-h-0 flex-1 flex-col' }
})
export class ConversationList {
  readonly conversations = input.required<ConversationView[]>();
  readonly selected = input<string | null>(null);
  readonly pick = output<string>();
  readonly browse = output<void>();

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly query = signal('');

  protected readonly matching = computed(() => {
    const term = this.query().trim().toLowerCase();

    return term
      ? this.conversations().filter(row => row.title.toLowerCase().includes(term))
      : this.conversations();
  });

  protected search(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }
}