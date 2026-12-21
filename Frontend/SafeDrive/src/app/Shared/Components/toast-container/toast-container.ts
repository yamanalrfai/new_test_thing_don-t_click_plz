
import { Component, inject } from '@angular/core';
import { ToastService } from '../../../Core/Services/toast-service';

@Component({
  selector: 'app-toast-container',
  imports: [],
  templateUrl: './toast-container.html',
  styleUrl: './toast-container.css'
})
export class ToastContainer {
  toastService = inject(ToastService);
}
