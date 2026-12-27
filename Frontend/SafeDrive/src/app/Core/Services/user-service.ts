import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { SafeDriveRole } from '../../Models/auth.models';
import {
  ChangeUserRoleRequest,
  CreateUserRequest,
  EditOwnProfileRequest,
  UserItem,
  UserListQuery
} from '../../Models/user.models';

@Service()
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/users`;
  private readonly authUrl = `${environment.apiUrl}/auth`;
  private readonly backendOrigin = environment.apiUrl.replace(/\/api\/?$/, '');

  getUsers(query: UserListQuery = {}): Observable<UserItem[]> {
    let params = new HttpParams();

    if (query.search?.trim()) {
      params = params.set('search', query.search.trim());
    }

    if (query.roleId !== undefined && query.roleId !== null) {
      params = params.set('roleId', String(query.roleId));
    }

    if (query.isActive !== undefined && query.isActive !== null) {
      params = params.set('isActive', String(query.isActive));
    }

    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
    }

    if (query.descending !== undefined) {
      params = params.set('descending', String(query.descending));
    }

    params = params
      .set('page', String(query.page ?? 1))
      .set('pageSize', String(query.pageSize ?? 10));

    return this.http.get<UserItem[]>(this.baseUrl, { params });
  }

  getUserById(id: number): Observable<UserItem> {
    return this.http.get<UserItem>(`${this.baseUrl}/${id}`);
  }

  createUser(body: CreateUserRequest): Observable<UserItem> {
    return this.http.post<UserItem>(this.baseUrl, body);
  }

  changeRole(id: number, role: SafeDriveRole): Observable<UserItem> {
    const body: ChangeUserRoleRequest = {
      userId: id,
      role
    };

    return this.http.patch<UserItem>(`${this.baseUrl}/${id}/role`, body);
  }

  activateUser(id: number): Observable<UserItem> {
    return this.http.patch<UserItem>(`${this.baseUrl}/${id}/activate`, {});
  }

  deactivateUser(id: number): Observable<UserItem> {
    return this.http.patch<UserItem>(`${this.baseUrl}/${id}/deactivate`, {});
  }

  updateOwnProfile(body: EditOwnProfileRequest): Observable<void> {
    return this.http.put<void>(`${this.authUrl}/profile`, body);
  }

  uploadOwnPhoto(file: File): Observable<{ imageUrl: string }> {
    const body = new FormData();
    body.append('file', file);
    return this.http.post<{ imageUrl: string }>(
      `${this.authUrl}/profile/upload-image`,
      body
    );
  }

  resolveImageUrl(imageUrl?: string | null): string | null {
    if (!imageUrl?.trim()) {
      return null;
    }

    const trimmed = imageUrl.trim();
    if (/^https?:\/\//i.test(trimmed)) {
      return trimmed;
    }

    return trimmed.startsWith('/')
      ? `${this.backendOrigin}${trimmed}`
      : `${this.backendOrigin}/${trimmed}`;
  }
}
