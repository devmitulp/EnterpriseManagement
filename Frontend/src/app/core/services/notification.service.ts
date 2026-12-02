import { inject, Injectable } from '@angular/core';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ConfirmActionOptions } from '@shared/models/ui-feedback.model';

const DEFAULT_TOAST_LIFE_MS = 4000;

/**
 * NotificationService
 *
 * Centralized root singleton for toast notifications and confirmation dialogs.
 * Wraps PrimeNG MessageService and ConfirmationService with strongly typed methods.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  success(summary: string, detail?: string, life = DEFAULT_TOAST_LIFE_MS): void {
    this.addMessage('success', summary, detail, life);
  }

  info(summary: string, detail?: string, life = DEFAULT_TOAST_LIFE_MS): void {
    this.addMessage('info', summary, detail, life);
  }

  warn(summary: string, detail?: string, life = DEFAULT_TOAST_LIFE_MS): void {
    this.addMessage('warn', summary, detail, life);
  }

  error(summary: string, detail?: string, life = DEFAULT_TOAST_LIFE_MS): void {
    this.addMessage('error', summary, detail, life);
  }

  clear(): void {
    this.messageService.clear();
  }

  confirmAction(options: ConfirmActionOptions): void {
    this.confirmationService.confirm({
      header: options.header,
      message: options.message,
      acceptLabel: options.acceptLabel ?? 'Confirm',
      rejectLabel: options.rejectLabel ?? 'Cancel',
      accept: options.accept,
      reject: options.reject,
    });
  }

  confirmDelete(options: ConfirmActionOptions): void {
    this.confirmationService.confirm({
      header: options.header,
      message: options.message,
      acceptLabel: options.acceptLabel ?? 'Delete',
      rejectLabel: options.rejectLabel ?? 'Cancel',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: options.accept,
      reject: options.reject,
    });
  }

  private addMessage(
    severity: 'success' | 'info' | 'warn' | 'error',
    summary: string,
    detail: string | undefined,
    life: number,
  ): void {
    this.messageService.add({
      severity,
      summary,
      detail,
      life,
    });
  }
}
