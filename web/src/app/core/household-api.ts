import { Injectable, inject } from '@angular/core';
import { ApiClient } from './api-client';
import { HouseholdDetails, HouseholdPage, HouseholdRole } from './household.model';

@Injectable({ providedIn: 'root' })
export class HouseholdApi {
  private readonly api = inject(ApiClient);
  list(page = 1, pageSize = 20) {
    return this.api.request<HouseholdPage>(`/households?page=${page}&pageSize=${pageSize}`);
  }
  get(id: string) {
    return this.api.request<HouseholdDetails>(`/households/${id}`);
  }
  create(name: string) {
    return this.api.request<{ id: string }>('/households', 'POST', { name });
  }
  rename(id: string, name: string) {
    return this.api.request(`/households/${id}`, 'PUT', { name });
  }
  invite(id: string, role: HouseholdRole) {
    return this.api.request<{ id: string; token: string; expiresAtUtc: string }>(
      `/households/${id}/invitations`,
      'POST',
      { role },
    );
  }
  accept(token: string) {
    return this.api.request<{ id: string }>('/households/invitations/accept', 'POST', { token });
  }
  revoke(id: string, invitationId: string) {
    return this.api.request(`/households/${id}/invitations/${invitationId}`, 'DELETE');
  }
  role(id: string, memberId: string, role: HouseholdRole) {
    return this.api.request(`/households/${id}/members/${encodeURIComponent(memberId)}`, 'PUT', { role });
  }
  remove(id: string, memberId: string) {
    return this.api.request(`/households/${id}/members/${encodeURIComponent(memberId)}`, 'DELETE');
  }
}
