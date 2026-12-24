import { Component, input, output, signal } from '@angular/core';

const MAX_BYTES = 10 * 1024 * 1024;

const ALLOWED = [
  'image/png', 'image/jpeg', 'image/gif', 'image/webp',
  'application/pdf', 'text/plain', 'application/zip',
  'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
  'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
];

@Component({
  selector: 'app-message-composer',
  templateUrl: './message-composer.html'
})
export class MessageComposer {
  readonly recipient = input<string>('');
  readonly disabled = input(false);
  readonly uploading = input(false);
  readonly send = output<{ text: string; file: File | null }>();

  protected readonly draft = signal('');
  protected readonly file = signal<File | null>(null);
  protected readonly problem = signal<string | null>(null);

  protected update(event: Event): void {
    this.draft.set((event.target as HTMLTextAreaElement).value);
  }

  protected pick(event: Event): void {
    const input = event.target as HTMLInputElement;
    const chosen = input.files?.[0] ?? null;

    input.value = '';

    if (!chosen) return;

    if (chosen.size > MAX_BYTES) {
      this.problem.set('Files must be under 10 MB.');
      return;
    }

    if (!ALLOWED.includes(chosen.type)) {
      this.problem.set('That file type is not allowed.');
      return;
    }

    this.problem.set(null);
    this.file.set(chosen);
  }

  protected clearFile(): void {
    this.file.set(null);
    this.problem.set(null);
  }

  protected submit(): void {
    const text = this.draft().trim();
    const file = this.file();

    if (this.disabled() || this.uploading()) return;
    if (!text && !file) return;

    this.send.emit({ text, file });
    this.draft.set('');
    this.file.set(null);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.submit();
    }
  }

  protected size(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;

    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}