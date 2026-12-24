import { Component, computed, input, output, signal } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';

@Component({
  selector: 'app-user-directory',
  templateUrl: './user-directory.html'
})
export class UserDirectory {
  readonly users = input.required<string[]>();
  readonly choose = output<string>();
  readonly group = output<void>();
  readonly dismiss = output<void>();

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly query = signal('');

  protected readonly matching = computed(() => {
    const term = this.query().trim().toLowerCase();

    return term
      ? this.users().filter(name => name.toLowerCase().includes(term))
      : this.users();
  });

  protected search(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') this.dismiss.emit();
  }
}