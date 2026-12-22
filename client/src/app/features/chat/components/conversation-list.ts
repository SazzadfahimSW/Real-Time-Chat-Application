import { Component, input, output } from '@angular/core';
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
}