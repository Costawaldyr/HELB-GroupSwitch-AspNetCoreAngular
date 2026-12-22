export interface StudyBlock {
  id: number;
  name: string;
}

export interface StudentGroup {
  id: number;
  name: string;
  capacity: number | null;
  studyBlockId: number | null;
  assignedCount: number;
}

export interface StudyBlockRequest {
  name: string;
}

export interface CreateStudentGroupRequest {
  studyBlockId: number;
  name: string;
  capacity: number;
}

export interface UpdateStudentGroupRequest {
  name: string;
  capacity: number;
}
