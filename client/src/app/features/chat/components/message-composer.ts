import { Component, input, output, signal } from '@angular/core';

@Component({
  selector: 'app-message-composer',
  templateUrl: './message-composer.html',
  styleUrl: './message-composer.css'
})
export class MessageComposer {
  readonly recipient = input<string>('');
  readonly disabled = input(false);
  readonly send = output<string>();

  protected readonly draft = signal('');

  protected update(event: Event): void {
    this.draft.set((event.target as HTMLTextAreaElement).value);
  }

  protected submit(): void {
    const text = this.draft().trim();

    if (!text || this.disabled()) return;

    this.send.emit(text);
    this.draft.set('');
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.submit();
    }
  }
}