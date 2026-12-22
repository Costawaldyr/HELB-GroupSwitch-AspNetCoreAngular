export interface UpdateAssignmentRequest {
  studentGroupId: number;
}

export interface DistributionPlacement {
  studentId: number;
  studentName: string;
  groupId: number;
  groupName: string;
  categoryCode: string | null;
}

export interface DistributionUnplaced {
  studentId: number;
  studentName: string;
  reason: string;
}

export interface DistributionGroupLoad {
  groupId: number;
  groupName: string;
  capacity: number | null;
  assignedCount: number;
  addedCount: number;
}

export interface DistributionPlan {
  studyBlockId: number;
  studyBlockName: string;
  seed: number;
  placements: DistributionPlacement[];
  unplaced: DistributionUnplaced[];
  groupLoads: DistributionGroupLoad[];
}
