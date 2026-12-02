import { TestBed } from '@angular/core/testing';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { vi } from 'vitest';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  let service: NotificationService;
  let messageService: MessageService;
  let confirmationService: ConfirmationService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [MessageService, ConfirmationService],
    });
    service = TestBed.inject(NotificationService);
    messageService = TestBed.inject(MessageService);
    confirmationService = TestBed.inject(ConfirmationService);
  });

  it('delegates success, info, warn, and error notifications to MessageService', () => {
    const addSpy = vi.spyOn(messageService, 'add');

    service.success('Saved', 'Record updated');
    service.info('Info', 'Sync started');
    service.warn('Warning', 'Check input');
    service.error('Error', 'Request failed', 6000);

    expect(addSpy).toHaveBeenCalledTimes(4);
    expect(addSpy).toHaveBeenNthCalledWith(1, {
      severity: 'success',
      summary: 'Saved',
      detail: 'Record updated',
      life: 4000,
    });
    expect(addSpy).toHaveBeenNthCalledWith(4, {
      severity: 'error',
      summary: 'Error',
      detail: 'Request failed',
      life: 6000,
    });
  });

  it('delegates confirmAction and confirmDelete to ConfirmationService', () => {
    const confirmSpy = vi
      .spyOn(confirmationService, 'confirm')
      .mockImplementation((c: Confirmation) => {
        c.accept?.();
        return confirmationService;
      });
    const acceptFn = vi.fn();
    const rejectFn = vi.fn();

    service.confirmAction({
      header: 'Confirm Action',
      message: 'Proceed?',
      accept: acceptFn,
      reject: rejectFn,
    });

    expect(acceptFn).toHaveBeenCalledTimes(1);
    expect(confirmSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        header: 'Confirm Action',
        message: 'Proceed?',
        acceptLabel: 'Confirm',
        rejectLabel: 'Cancel',
      }),
    );

    service.confirmDelete({
      header: 'Delete Item',
      message: 'Are you sure?',
      accept: acceptFn,
    });

    expect(acceptFn).toHaveBeenCalledTimes(2);
    expect(confirmSpy).toHaveBeenLastCalledWith(
      expect.objectContaining({
        header: 'Delete Item',
        acceptLabel: 'Delete',
        acceptButtonProps: { severity: 'danger' },
      }),
    );
  });
});
