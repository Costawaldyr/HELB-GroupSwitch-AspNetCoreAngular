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

export interface CreateStudentRequest {
  studentNumber: string;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  password: string;
}

export interface UpdateStudentRequest {
  studentNumber: string;
  email: string;
  firstName: string;
  lastName: string;
}

export interface StudentListQuery {
  search?: string;
  studyBlockId?: number;
  virtualCategoryId?: number;
  isAssigned?: boolean;
  page: number;
  pageSize: number;
}
