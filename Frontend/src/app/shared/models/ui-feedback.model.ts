export type UiTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

export interface ConfirmActionOptions {
  readonly header: string;
  readonly message: string;
  readonly acceptLabel?: string;
  readonly rejectLabel?: string;
  readonly accept: () => void;
  readonly reject?: () => void;
}
