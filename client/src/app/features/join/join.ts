import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ChatApi } from '../../data/chat-api';
import { InvitePreview } from '../../domain/models';

@Component({
  selector: 'app-join',
  templateUrl: './join.html'
})
export class Join implements OnInit {
  private readonly api = inject(ChatApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly preview = signal<InvitePreview | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  private token = '';

  async ngOnInit(): Promise<void> {
    this.token = this.route.snapshot.paramMap.get('token') ?? '';

    try {
      this.preview.set(await firstValueFrom(this.api.previewInvite(this.token)));
    } catch {
      this.error.set('That invite link is not valid, or it has been revoked.');
    }
  }

  protected async join(): Promise<void> {
    this.busy.set(true);

    try {
      await firstValueFrom(this.api.joinInvite(this.token));

      void this.router.navigate(['/chat']);
    } catch {
      this.error.set('Could not join that group.');
      this.busy.set(false);
    }
  }

  protected cancel(): void {
    void this.router.navigate(['/chat']);
  }
}