export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface StudentResponse {
  id: number;
  studentNumber: string;
  userId: string;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  assignments: AssignmentResponse[];
  virtualCategories: VirtualCategoryResponse[];
}

export interface AssignmentResponse {
  studentGroupId: number;
  studentGroupName: string;
  studyBlockId: number;
  studyBlockName: string;
}

export interface VirtualCategoryResponse {
  id: number;
  name: string;
}

export interface InitialAssignmentRequest {
  studyBlockId: number;
  studentGroupId: number;
}

export interface CreateStudentRequest {
  studentNumber: string;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  password: string;
  assignments: InitialAssignmentRequest[];
}

export interface UpdateStudentRequest {
  studentNumber: string;
  email: string;
  firstName: string;
  lastName: string;
}

export interface StudentListQuery {
  search?: string;
  studyBlockIds?: number[];
  virtualCategoryId?: number;
  isAssigned?: boolean;
  page: number;
  pageSize: number;
}

export interface StudyBlockOption {
  id: number;
  name: string;
}

export interface StudentGroupOption {
  id: number;
  name: string;
  studyBlockId: number;
  capacity?: number | null;
  assignedCount?: number;
}
