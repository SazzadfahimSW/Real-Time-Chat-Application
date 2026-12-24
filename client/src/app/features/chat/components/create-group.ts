import { Component, computed, input, output, signal } from '@angular/core';
import { avatarBackground, initial } from '../../../domain/avatar';

@Component({
  selector: 'app-create-group',
  templateUrl: './create-group.html'
})
export class CreateGroup {
  readonly users = input.required<string[]>();
  readonly create = output<{ name: string; members: string[] }>();
  readonly dismiss = output<void>();

  protected readonly background = avatarBackground;
  protected readonly initial = initial;

  protected readonly name = signal('');
  protected readonly query = signal('');
  protected readonly picked = signal<string[]>([]);

  protected readonly matching = computed(() => {
    const term = this.query().trim().toLowerCase();

    return term
      ? this.users().filter(user => user.toLowerCase().includes(term))
      : this.users();
  });

  protected readonly ready = computed(() =>
    this.name().trim().length > 0 && this.picked().length > 0);

  protected isPicked(user: string): boolean {
    return this.picked().includes(user);
  }

  protected toggle(user: string): void {
    this.picked.update(current =>
      current.includes(user)
        ? current.filter(name => name !== user)
        : [...current, user]);
  }

  protected setName(event: Event): void {
    this.name.set((event.target as HTMLInputElement).value);
  }

  protected search(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected submit(): void {
    if (!this.ready()) return;

    this.create.emit({ name: this.name().trim(), members: this.picked() });
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') this.dismiss.emit();
  }
}