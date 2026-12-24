import { DatePipe } from '@angular/common';
import { Component, ElementRef, computed, effect, input, output, viewChild } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';
import { groupMessages } from '../../../domain/grouping';
import { ChatMessage } from '../../../domain/models';

@Component({
  selector: 'app-message-thread',
  imports: [DatePipe],
  templateUrl: './message-thread.html',
  host: { class: 'flex min-h-0 flex-1' }
})
export class MessageThread {
  readonly messages = input.required<ChatMessage[]>();
  readonly me = input.required<string | null>();
  readonly showSender = input(false);
  readonly loading = input(false);
  readonly hasOlder = input(false);
  readonly older = output<void>();

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly sections = computed(() =>
    groupMessages(this.messages(), this.me(), new Date()));

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');
  readonly attachmentUrls = input.required<Record<string, string>>();

  protected size(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;

    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  constructor() {
    effect(() => {
      this.messages();

      const element = this.scroller()?.nativeElement;

      if (element) setTimeout(() => (element.scrollTop = element.scrollHeight));
    });
  }
}