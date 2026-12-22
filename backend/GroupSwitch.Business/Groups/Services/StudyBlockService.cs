using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Common.Guards;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using System.Collections.Generic;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Groups.Interfaces;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Business.Groups.Services
{
	public class StudyBlockService : IStudyBlockService
	{
		private const string NameField = "name";

		private readonly IStudyBlockRepository _studyBlockRepository;

		public StudyBlockService(IStudyBlockRepository studyBlockRepository)
		{
			_studyBlockRepository = studyBlockRepository;
		}

		public Task<IReadOnlyList<StudyBlock>> GetAllAsync(CancellationToken cancellationToken)
		{
			return _studyBlockRepository.GetAllAsync(cancellationToken);
		}

		public async Task<StudyBlock> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			StudyBlock? studyBlock = await _studyBlockRepository.GetByIdAsync(id, cancellationToken);
			if (studyBlock is null)
			{
				throw new StudyBlockNotFoundException(id);
			}

			return studyBlock;
		}

		public async Task<StudyBlock> CreateAsync(NewStudyBlock newStudyBlock, CancellationToken cancellationToken)
		{
			string name = newStudyBlock.Name.Trim();
			await EnsureNameIsFreeAsync(name, cancellationToken);

			StudyBlock studyBlock = new StudyBlock { Name = name };
			await _studyBlockRepository.AddAsync(studyBlock, cancellationToken);
			return studyBlock;
		}

		public async Task<StudyBlock> UpdateAsync(int id, NewStudyBlock update, CancellationToken cancellationToken)
		{
			StudyBlock studyBlock = await GetByIdAsync(id, cancellationToken);
			string name = update.Name.Trim();

			bool isNameChanged = studyBlock.Name != name;
			if (isNameChanged)
			{
				await EnsureNameIsFreeAsync(name, cancellationToken);
			}

			studyBlock.Name = name;
			await _studyBlockRepository.SaveChangesAsync(cancellationToken);
			return studyBlock;
		}

		public async Task DeleteAsync(int id, CancellationToken cancellationToken)
		{
			StudyBlock studyBlock = await GetByIdAsync(id, cancellationToken);
			if (studyBlock.Groups.Count > 0)
			{
				throw new StudyBlockNotEmptyException(id);
			}

			await _studyBlockRepository.DeleteAsync(studyBlock, cancellationToken);
		}

		private Task EnsureNameIsFreeAsync(string name, CancellationToken cancellationToken)
		{
			UniqueCheck nameCheck = new UniqueCheck(NameField, name, _studyBlockRepository.ExistsByNameAsync);
			return UniqueValueGuard.EnsureAllAreFreeAsync([nameCheck], cancellationToken);
		}
	}
}