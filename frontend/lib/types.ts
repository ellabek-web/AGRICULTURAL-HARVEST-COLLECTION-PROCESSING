export interface UserProfile {
  userId: number;
  username: string;
  fullName: string;
  isActive: boolean;
  roles: string[];
  permissions: string[];
}

export interface LoginResponse {
  token: string;
  user: UserProfile;
}

export interface GroupSummary {
  groupId: number;
  groupCode: string;
  groupName: string;
  description: string;
  isActive: boolean;
  memberCount: number;
  activeMemberCount: number;
  totalHarvestedKg: number;
  totalCleanKg: number;
  totalRejectedKg: number;
  cleaningEfficiencyPercent: number;
  groupLeaderName: string | null;
  groupLeaderPhone: string | null;
}

export interface MemberItem {
  memberId: number;
  groupId: number;
  fullName: string;
  memberCode: string;
  phone: string;
  isActive: boolean;
  createdAt: string;
  email: string;
  address: string;
  identificationNumber: string;
  joinedDate: string | null;
  notes: string;
  isGroupLeader: boolean;
}

export interface GroupDetail {
  groupId: number;
  groupCode: string;
  groupName: string;
  description: string;
  isActive: boolean;
  createdAt: string;
  totalHarvestedKg: number;
  totalProcessedKg: number;
  totalCleanKg: number;
  totalRejectedKg: number;
  cleaningEfficiencyPercent: number;
  rejectionRatePercent: number;
  members: MemberItem[];
}

export interface HarvestItem {
  harvestId: number;
  transactionRef: string;
  groupId: number;
  groupCode: string;
  groupName: string;
  recordedByUserId: number;
  recordedByName: string;
  harvestDate: string;
  totalKg: number;
  processedKg: number;
  cleanKg: number;
  rejectedKg: number;
  remainingKg: number;
  status: "Pending" | "PartiallyProcessed" | "Completed";
  notes: string;
  duplicateConfirmed: boolean;
  createdAt: string;
}

export interface DuplicateCheckResult {
  hasDuplicate: boolean;
  existingCount: number;
  existingRefs: string[];
}

export interface ProcessingItem {
  processingId: number;
  processingRef: string;
  harvestId: number;
  harvestTransactionRef: string;
  groupId: number;
  groupCode: string;
  groupName: string;
  harvestDate: string;
  harvestTotalKg: number;
  recordedByUserId: number;
  recordedByName: string;
  processingDate: string;
  cleanKg: number;
  rejectedKg: number;
  processedKg: number;
  cleaningEfficiencyPercent: number;
  rejectionRatePercent: number;
  rejectionReason: string | null;
  isDiscarded: boolean;
  disposalDate: string | null;
  disposalNotes: string | null;
  createdAt: string;
}

export interface GroupProductionRow {
  groupId: number;
  groupCode: string;
  groupName: string;
  isActive: boolean;
  harvestTransactions: number;
  processingBatches: number;
  totalHarvestedKg: number;
  totalProcessedKg: number;
  pendingKg: number;
  totalCleanKg: number;
  totalRejectedKg: number;
  cleaningEfficiencyPercent: number;
  rejectionRatePercent: number;
}

export interface DashboardSummary {
  referenceDate: string;
  todayHarvestedKg: number;
  todayCleanKg: number;
  todayRejectedKg: number;
  pendingHarvestCount: number;
  pendingProcessingKg: number;
  periodTotalHarvestedKg: number;
  periodTotalProcessedKg: number;
  periodTotalCleanKg: number;
  periodTotalRejectedKg: number;
  periodCleaningEfficiencyPercent: number;
  periodRejectionRatePercent: number;
  topProducingGroupName: string | null;
  topProducingGroupCleanKg: number;
  groupBreakdown: GroupProductionRow[];
  recentHarvests: HarvestItem[];
  recentProcessing: ProcessingItem[];
}

export interface MonthlyProductionRow {
  year: number;
  month: number;
  monthLabel: string;
  groupId: number | null;
  groupName: string;
  totalHarvestedKg: number;
  totalProcessedKg: number;
  totalCleanKg: number;
  totalRejectedKg: number;
  cleaningEfficiencyPercent: number;
  rejectionRatePercent: number;
}

export interface AnnualProductionSummary {
  year: number;
  totalHarvestedKg: number;
  totalProcessedKg: number;
  totalCleanKg: number;
  totalRejectedKg: number;
  cleaningEfficiencyPercent: number;
  rejectionRatePercent: number;
  monthlyTotals: MonthlyProductionRow[];
  groupTotals: GroupProductionRow[];
}

export interface UserSummary {
  userId: number;
  username: string;
  fullName: string;
  isActive: boolean;
  createdAt: string;
  roleIds: number[];
  roles: string[];
}

export interface RoleItem {
  roleId: number;
  roleName: string;
  description: string;
  permissions: string[];
  assignedUserCount: number;
}

export interface PermissionDefinition {
  key: string;
  label: string;
  description: string;
}

export interface AuditLogItem {
  logId: number;
  userId: number | null;
  username: string;
  action: string;
  entityName: string;
  entityId: string;
  details: string;
  createdAt: string;
}
