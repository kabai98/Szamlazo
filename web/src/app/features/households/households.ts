import { Component, OnDestroy, effect, inject, signal, untracked } from '@angular/core';
import { FormField, form, maxLength, required } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { HouseholdApi } from '../../core/household-api';
import { HouseholdData } from '../../core/household-data';
import {
  HouseholdDetails,
  HouseholdMember,
  HouseholdPage,
  HouseholdRole,
  HouseholdSummary,
  householdRoles,
} from '../../core/household.model';
import { errorText } from '../../core/session-data';

@Component({
  selector: 'app-households',
  imports: [FormField, RouterLink],
  templateUrl: './households.html',
  styleUrl: './households.css',
})
export class Households implements OnDestroy {
  private readonly api = inject(HouseholdApi);
  private readonly router = inject(Router);
  private readonly params = toSignal(inject(ActivatedRoute).paramMap);
  readonly households = inject(HouseholdData);
  readonly roles = householdRoles;
  readonly pageNumber = signal(1);
  readonly list = signal<HouseholdPage | null>(null);
  readonly detail = signal<HouseholdDetails | null>(null);
  readonly busy = signal(false);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly invitationLink = signal('');
  readonly pendingRemoval = signal<HouseholdMember | null>(null);
  readonly createModel = signal({ name: '' });
  readonly createForm = form(this.createModel, (path) => {
    required(path.name);
    maxLength(path.name, 120);
  });
  readonly renameModel = signal({ name: '' });
  readonly renameForm = form(this.renameModel, (path) => {
    required(path.name);
    maxLength(path.name, 120);
  });
  readonly invitationModel = signal({ role: 'member' });
  readonly invitationForm = form(this.invitationModel);
  private version = 0;

  constructor() {
    effect(() => {
      const id = this.params()?.get('id');
      const page = this.pageNumber();
      untracked(() => {
        this.invitationLink.set('');
        this.pendingRemoval.set(null);
        void this.load(id ?? null, page);
      });
    });
  }
  ngOnDestroy(): void {
    this.version++;
  }
  private async load(id: string | null, page = this.pageNumber()): Promise<void> {
    const version = ++this.version;
    this.loading.set(true);
    this.error.set('');
    this.detail.set(null);
    try {
      if (id) {
        const detail = await this.api.get(id);
        if (version !== this.version) return;
        this.detail.set(detail);
        this.renameModel.set({ name: detail.name });
      } else {
        const list = await this.api.list(page);
        if (version === this.version) this.list.set(list);
      }
    } catch (error) {
      if (version === this.version) this.error.set(errorText(error));
    } finally {
      if (version === this.version) this.loading.set(false);
    }
  }
  retry(): void {
    void this.load(this.params()?.get('id') ?? null);
  }
  create(): void {
    if (this.createForm().invalid()) return;
    void this.run(async () => {
      const result = await this.api.create(this.createModel().name.trim());
      await this.households.reload();
      await this.router.navigate(['/households', result.id]);
    });
  }
  rename(): void {
    const detail = this.detail();
    if (!detail || this.renameForm().invalid()) return;
    void this.run(async () => {
      await this.api.rename(detail.id, this.renameModel().name.trim());
      await this.load(detail.id);
      await this.households.reload();
      this.message.set('A háztartás nevét elmentettük.');
    });
  }
  invite(): void {
    const detail = this.detail();
    if (!detail) return;
    void this.run(async () => {
      const result = await this.api.invite(detail.id, this.invitationModel().role as HouseholdRole);
      this.invitationLink.set(location.origin + '/households/join#' + result.token);
      await this.load(detail.id);
      this.message.set('A meghívó 7 napig érvényes és egyszer használható. A link csak most másolható ki.');
    });
  }
  async copyInvitation(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.invitationLink());
      this.message.set('A meghívólinket a vágólapra másoltuk.');
    } catch {
      this.error.set('A linket jelöld ki és másold ki kézzel.');
    }
  }
  revoke(invitationId: string): void {
    const detail = this.detail();
    if (!detail) return;
    void this.run(async () => {
      await this.api.revoke(detail.id, invitationId);
      this.invitationLink.set('');
      await this.load(detail.id);
      this.message.set('A meghívót visszavontuk.');
    });
  }
  roleChanged(member: HouseholdMember, event: Event): void {
    const select = event.target as HTMLSelectElement;
    const role = select.value as HouseholdRole;
    select.value = member.role;
    const detail = this.detail();
    if (!detail || role === member.role) return;
    void this.run(async () => {
      await this.api.role(detail.id, member.accountId, role);
      await this.load(detail.id);
      await this.households.reload();
      this.message.set('A szerepkör megváltozott.');
    });
  }
  remove(): void {
    const detail = this.detail();
    const member = this.pendingRemoval();
    if (!detail || !member) return;
    void this.run(async () => {
      await this.api.remove(detail.id, member.accountId);
      this.pendingRemoval.set(null);
      if (member.isCurrentAccount) {
        if (this.households.selected()?.id === detail.id) this.households.select(null);
        await this.router.navigateByUrl('/households');
      } else await this.load(detail.id);
      await this.households.reload();
      this.message.set('A tagság megszűnt. A közös kiadások megmaradtak.');
    });
  }
  openLedger(household: HouseholdSummary | HouseholdDetails): void {
    this.households.select({
      id: household.id,
      name: household.name,
      role: household.role,
      memberCount: 'members' in household ? household.members.length : household.memberCount,
      createdAtUtc: 'createdAtUtc' in household ? household.createdAtUtc : '',
    });
    void this.router.navigateByUrl('/expenses');
  }
  date(value: string): string {
    return new Intl.DateTimeFormat('hu-HU', { dateStyle: 'medium', timeStyle: 'short' }).format(
      new Date(value.endsWith('Z') ? value : value + 'Z'),
    );
  }
  invitationStatus(value: { accepted: boolean; closedAtUtc: string | null; expiresAtUtc: string }): string {
    return value.accepted
      ? 'Elfogadva'
      : value.closedAtUtc
        ? 'Visszavonva'
        : new Date(value.expiresAtUtc.endsWith('Z') ? value.expiresAtUtc : value.expiresAtUtc + 'Z').getTime() <=
            Date.now()
          ? 'Lejárt'
          : 'Aktív';
  }
  private async run(work: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await work();
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.busy.set(false);
    }
  }
}
