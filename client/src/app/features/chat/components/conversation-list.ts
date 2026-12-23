import { Component, computed, input, output, signal } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';
import { Contact } from '../../../domain/models';

@Component({
  selector: 'app-conversation-list',
  templateUrl: './conversation-list.html',
  styleUrl: './conversation-list.css'
})
export class ConversationList {
  readonly contacts = input.required<Contact[]>();
  readonly selected = input<string | null>(null);
  readonly pick = output<string>();

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly query = signal('');

  protected readonly matching = computed(() => {
    const term = this.query().trim().toLowerCase();

    return term
      ? this.contacts().filter(contact => contact.userName.toLowerCase().includes(term))
      : this.contacts();
  });

  protected readonly online = computed(() => this.matching().filter(contact => contact.online));
  protected readonly offline = computed(() => this.matching().filter(contact => !contact.online));

  protected search(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }
}