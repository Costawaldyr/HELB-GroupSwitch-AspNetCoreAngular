using GroupSwitch.Business.Distribution.Interfaces;
using GroupSwitch.Business.Distribution.Models;
using GroupSwitch.Business.Distribution.Rules;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Business.Distribution.Services
{
	// Eligible students are those who have no assignment in any block yet (typically just imported with etudiants.csv).
	// The distribution is plain rules plus a seeded random draw: no AI takes part in it.
	public class DistributionService : IDistributionService
	{
		private readonly IStudyBlockRepository _studyBlockRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IStudentRepository _studentRepository;
		private readonly IAssignmentRepository _assignmentRepository;

		public DistributionService(
			IStudyBlockRepository studyBlockRepository,
			IStudentGroupRepository studentGroupRepository,
			IStudentRepository studentRepository,
			IAssignmentRepository assignmentRepository)
		{
			_studyBlockRepository = studyBlockRepository;
			_studentGroupRepository = studentGroupRepository;
			_studentRepository = studentRepository;
			_assignmentRepository = assignmentRepository;
		}

		public Task<DistributionPlan> PreviewAsync(int studyBlockId, int? seed, CancellationToken cancellationToken)
		{
			return PlanAsync(studyBlockId, seed ?? Random.Shared.Next(), cancellationToken);
		}

		public async Task<DistributionPlan> ApplyAsync(int studyBlockId, int seed, CancellationToken cancellationToken)
		{
			DistributionPlan plan = await PlanAsync(studyBlockId, seed, cancellationToken);

			foreach (PlannedPlacement placement in plan.Placements)
			{
				await _assignmentRepository.AddAsync(
					new Assignment { StudentId = placement.StudentId, StudentGroupId = placement.GroupId, StudyBlockId = studyBlockId },
					cancellationToken);
			}

			// One save: every placement is stored, or none.
			await _assignmentRepository.SaveChangesAsync(cancellationToken);

			return plan;
		}

		private async Task<DistributionPlan> PlanAsync(int studyBlockId, int seed, CancellationToken cancellationToken)
		{
			StudyBlock studyBlock = await _studyBlockRepository.GetByIdAsync(studyBlockId, cancellationToken)
				?? throw new StudyBlockNotFoundException(studyBlockId);

			IReadOnlyList<StudentGroup> groups = await _studentGroupRepository.GetByStudyBlockIdAsync(studyBlockId, cancellationToken);
			IReadOnlyList<Student> students = await _studentRepository.GetWithoutAssignmentsAsync(cancellationToken);

			(IReadOnlyList<PlannedPlacement> placements, IReadOnlyList<UnplacedStudent> unplaced, IReadOnlyList<GroupLoad> loads) =
				InitialDistributionPlanner.Plan(
					students.Select(ToDistributionStudent).ToList(),
					groups.Select(group => new DistributionGroup(group.Id, group.Name, group.Capacity, group.Assignments.Count)).ToList(),
					seed);

			return new DistributionPlan(studyBlock.Id, studyBlock.Name, seed, placements, unplaced, loads);
		}

		private static DistributionStudent ToDistributionStudent(Student student)
		{
			string name = student.User is null ? student.StudentNumber : $"{student.User.FirstName} {student.User.LastName}";

			return new DistributionStudent(student.Id, name, student.VirtualCategories.Select(category => category.Code).ToList());
		}
	}
}
