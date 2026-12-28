import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { CurrentUser } from '../../../Models/auth.models';
import {
  extractApiError,
  formatRoleLabel,
  formatSafeDriveId,
  formatUserStatus,
  getUserInitials
} from '../../../Models/user.models';

// Same limits as the backend UploadUserImageDtoValidator.
const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_PHOTO_BYTES = 2 * 1024 * 1024;

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule, RouterLink],
  templateUrl: './profile.html',
  styleUrl: './profile.css'
})
export class Profile implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  readonly user = this.auth.user;
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly saving = signal(false);
  readonly saveError = signal('');
  readonly uploading = signal(false);
  readonly photoError = signal('');
  readonly brokenPhotoUrl = signal<string | null>(null);

  // A profile save also sends the photo URL, so the two requests must not overlap.
  readonly busy = computed(() => this.saving() || this.uploading() || this.loading());

  readonly photoUrl = computed(() => {
    const url = this.userService.resolveImageUrl(this.user()?.imageURL);
    return url === this.brokenPhotoUrl() ? null : url;
  });

  readonly formatRoleLabel = formatRoleLabel;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly formatUserStatus = formatUserStatus;
  readonly getUserInitials = getUserInitials;

  // Same rules as the backend UpdateProfileDtoValidator.
  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    phoneNumber: ['', [Validators.required, Validators.pattern(/^\+?[0-9]{8,15}$/)]]
  });

  ngOnInit(): void {
    const user = this.user();

    if (user) {
      this.fillForm(user);
    } else {
      this.loadProfile();
    }
  }

  loadProfile(): void {
    this.loading.set(true);
    this.loadError.set('');

    this.auth.loadCurrentUser()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: user => {
          // Keep edits the user has not saved yet, e.g. after a photo upload.
          if (this.form.pristine) this.fillForm(user);
        },
        error: error => this.loadError.set(
          extractApiError(error, 'Unable to load your profile.')
        )
      });
  }

  save(): void {
    const user = this.user();
    if (!user || this.busy()) return;

    this.saveError.set('');

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const values = this.form.getRawValue();
    this.saving.set(true);

    this.userService.updateOwnProfile({
      fullName: values.fullName.trim(),
      email: values.email.trim(),
      phoneNumber: values.phoneNumber,
      imageURL: user.imageURL ?? null
    })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Your profile was updated.');
          this.form.markAsPristine();
          this.loadProfile();
        },
        error: error => this.saveError.set(
          extractApiError(error, 'Unable to update your profile.')
        )
      });
  }

  resetForm(): void {
    const user = this.user();
    if (user) this.fillForm(user);
  }

  onPhotoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // lets the user pick the same file again
    if (!file || this.busy()) return;

    this.photoError.set('');

    if (!PHOTO_TYPES.includes(file.type)) {
      this.photoError.set('Choose a JPG, PNG, or WebP image.');
      return;
    }

    if (file.size === 0 || file.size > MAX_PHOTO_BYTES) {
      this.photoError.set('The photo must not be empty or larger than 2 MB.');
      return;
    }

    this.uploading.set(true);

    this.userService.uploadOwnPhoto(file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Your profile photo was updated.');
          this.loadProfile();
        },
        error: error => this.photoError.set(
          extractApiError(error, 'Unable to upload your photo.')
        )
      });
  }

  showError(name: 'fullName' | 'email' | 'phoneNumber'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  private fillForm(user: CurrentUser): void {
    this.saveError.set('');
    this.form.reset({
      fullName: user.fullName,
      email: user.email,
      phoneNumber: user.phoneNumber ?? ''
    });
  }
}
