import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { vi } from 'vitest';

import { AuthService } from '../../../Core/Services/auth';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { CurrentUser } from '../../../Models/auth.models';
import { Profile } from './profile';

const USER: CurrentUser = {
  id: 7,
  fullName: 'Test Driver',
  email: 'driver@example.com',
  phoneNumber: '+962790000000',
  role: 'Driver',
  status: 'Active',
  imageURL: '/images/users/old.png'
};

describe('Profile', () => {
  let fixture: ComponentFixture<Profile>;
  let component: Profile;

  const user = signal<CurrentUser | null>(null);
  const auth = { user: user.asReadonly(), loadCurrentUser: vi.fn() };
  const userService = {
    updateOwnProfile: vi.fn(),
    uploadOwnPhoto: vi.fn(),
    resolveImageUrl: (url?: string | null) => url ?? null
  };

  function pickFile(file: File): void {
    component.onPhotoSelected({ target: { files: [file], value: 'x' } } as unknown as Event);
  }

  beforeEach(async () => {
    vi.resetAllMocks();
    user.set(USER);
    auth.loadCurrentUser.mockImplementation(() => of(user()));

    await TestBed.configureTestingModule({
      imports: [Profile],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
        { provide: UserService, useValue: userService },
        { provide: ToastService, useValue: { success: vi.fn() } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Profile);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('shows the signed-in user in the form', () => {
    expect(component.form.getRawValue()).toEqual({
      fullName: 'Test Driver',
      email: 'driver@example.com',
      phoneNumber: '+962790000000'
    });
    expect(fixture.nativeElement.textContent).toContain('My Settings');
  });

  it('saves trimmed values, keeps the current photo, and reloads the user', () => {
    userService.updateOwnProfile.mockReturnValue(of(undefined));
    component.form.controls.fullName.setValue('  New Name ');
    component.form.markAsDirty();

    component.save();

    expect(userService.updateOwnProfile).toHaveBeenCalledWith({
      fullName: 'New Name',
      email: 'driver@example.com',
      phoneNumber: '+962790000000',
      imageURL: '/images/users/old.png'
    });
    expect(auth.loadCurrentUser).toHaveBeenCalledOnce();
    expect(component.form.pristine).toBe(true);
  });

  it('does not send an invalid phone number', () => {
    component.form.controls.phoneNumber.setValue('123');
    component.save();

    expect(userService.updateOwnProfile).not.toHaveBeenCalled();
    expect(component.showError('phoneNumber')).toBe(true);
  });

  it('shows the backend message when the email is already used', () => {
    userService.updateOwnProfile.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { detail: 'This email is already registered.' }
    })));

    component.save();

    expect(component.saveError()).toBe('This email is already registered.');
    expect(component.saving()).toBe(false);
  });

  it('rejects unsupported and oversized photos', () => {
    pickFile(new File(['x'], 'notes.txt', { type: 'text/plain' }));
    expect(component.photoError()).toContain('JPG');

    pickFile(new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'big.png', { type: 'image/png' }));
    expect(component.photoError()).toContain('2 MB');
    expect(userService.uploadOwnPhoto).not.toHaveBeenCalled();
  });

  it('uploads a photo without losing unsaved edits, and blocks saving meanwhile', () => {
    const upload = new Subject<{ imageUrl: string }>();
    userService.uploadOwnPhoto.mockReturnValue(upload);
    component.form.controls.fullName.setValue('Unsaved Name');
    component.form.markAsDirty();

    pickFile(new File(['x'], 'me.png', { type: 'image/png' }));
    component.save();
    expect(userService.updateOwnProfile).not.toHaveBeenCalled();

    user.set({ ...USER, imageURL: '/images/users/new.png' });
    upload.next({ imageUrl: '/images/users/new.png' });
    upload.complete();

    expect(component.photoUrl()).toBe('/images/users/new.png');
    expect(component.form.controls.fullName.value).toBe('Unsaved Name');
    expect(component.busy()).toBe(false);
  });
});
