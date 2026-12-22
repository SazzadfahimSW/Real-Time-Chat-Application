import { DatePipe } from '@angular/common';
import { Component, ElementRef, effect, input, output, viewChild } from '@angular/core';
import { ChatMessage } from '../../../domain/models';

@Component({
  selector: 'app-message-thread',
  imports: [DatePipe],
  templateUrl: './message-thread.html',
  styleUrl: './message-thread.css'
})
export class MessageThread {
  readonly messages = input.required<ChatMessage[]>();
  readonly me = input.required<string | null>();
  readonly loading = input(false);
  readonly hasOlder = input(false);
  readonly older = output<void>();

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  constructor() {
    effect(() => {
      this.messages();

      const element = this.scroller()?.nativeElement;

      if (element) setTimeout(() => (element.scrollTop = element.scrollHeight));
    });
  }

  protected isMine(message: ChatMessage): boolean {
    return message.from === this.me();
  }

  protected isPending(message: ChatMessage): boolean {
    return message.id === null;
  }
}