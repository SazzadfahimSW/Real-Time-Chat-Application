import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: string;
  title: string;
  body: string;
  conversationId: string;
}

@Injectable({ providedIn: 'root' })
export class Toasts {
  private static readonly Lifetime = 5000;
  private static readonly MaxVisible = 3;

  readonly items = signal<Toast[]>([]);

  show(toast: Omit<Toast, 'id'>): void {
    const id = crypto.randomUUID();

    this.items.update(current => [...current, { ...toast, id }].slice(-Toasts.MaxVisible));

    setTimeout(() => this.dismiss(id), Toasts.Lifetime);
  }

  dismiss(id: string): void {
    this.items.update(current => current.filter(toast => toast.id !== id));
  }

  clear(): void {
    this.items.set([]);
  }
}