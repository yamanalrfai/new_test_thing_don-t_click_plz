
import { inject, PLATFORM_ID, Service, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

export type ToastType = 'success' | 'error' | 'info' | 'warning';

export interface Toast {
  id: number;
  type: ToastType;
  title: string;
  message: string;
}

@Service()
export class ToastService {
  private platformId = inject(PLATFORM_ID);
  private nextId = 1;

  private toasts = signal<Toast[]>([]);
  readonly items = this.toasts.asReadonly();

  show(type: ToastType, message: string, title = '', duration = 4000) {
    if (!isPlatformBrowser(this.platformId)) return;

    const toast: Toast = {
      id: this.nextId++,
      type,
      title,
      message
    };

    this.toasts.update(list => [...list, toast]);

    setTimeout(() => this.remove(toast.id), duration);
  }

  success(message: string, title = 'Success') {
    this.show('success', message, title);
  }

  error(message: string, title = 'Error') {
    this.show('error', message, title, 6000);
  }

  info(message: string, title = 'Info') {
    this.show('info', message, title);
  }

  warning(message: string, title = 'Warning') {
    this.show('warning', message, title, 5000);
  }

  remove(id: number) {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }
}
