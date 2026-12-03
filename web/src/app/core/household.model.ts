export type HouseholdRole = 'owner' | 'member' | 'viewer';
export interface HouseholdSummary {
  id: string;
  name: string;
  role: HouseholdRole;
  memberCount: number;
  createdAtUtc: string;
}
export interface HouseholdPage {
  items: HouseholdSummary[];
  totalCount: number;
  page: number;
  pageSize: number;
}
export interface HouseholdMember {
  accountId: string;
  displayName: string;
  role: HouseholdRole;
  isCurrentAccount: boolean;
}
export interface HouseholdInvitation {
  id: string;
  role: HouseholdRole;
  expiresAtUtc: string;
  closedAtUtc: string | null;
  accepted: boolean;
}
export interface HouseholdDetails {
  id: string;
  name: string;
  role: HouseholdRole;
  members: HouseholdMember[];
  invitations: HouseholdInvitation[];
}
export const householdRoles: Record<HouseholdRole, string> = {
  owner: 'Tulajdonos',
  member: 'Tag',
  viewer: 'Megtekintő',
};
