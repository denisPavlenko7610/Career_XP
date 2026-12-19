using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class CourseSnapshot
	{
		private readonly ReadOnlyCollection<ContentId> _ownedCourseIds;
		private readonly ReadOnlyCollection<CourseProgressSnapshot> _studyProgress;

		public CourseSnapshot(IEnumerable<ContentId> ownedCourseIds)
			: this(ownedCourseIds, null)
		{
		}

		public CourseSnapshot(IEnumerable<ContentId> ownedCourseIds, IEnumerable<CourseProgressSnapshot> studyProgress)
		{
			if (ownedCourseIds == null)
			{
				throw new ArgumentNullException(nameof(ownedCourseIds));
			}

			List<ContentId> owned = new List<ContentId>();
			HashSet<ContentId> ownedSet = new HashSet<ContentId>();

			foreach (ContentId courseId in ownedCourseIds)
			{
				if (!courseId.IsValid || !ownedSet.Add(courseId))
				{
					throw new ArgumentException("Owned course ids must be unique valid ids", nameof(ownedCourseIds));
				}

				owned.Add(courseId);
			}

			_ownedCourseIds = owned.AsReadOnly();
			HasStudyProgress = studyProgress != null;

			List<CourseProgressSnapshot> progress = new List<CourseProgressSnapshot>();
			HashSet<ContentId> progressSet = new HashSet<ContentId>();

			if (studyProgress != null)
			{
				foreach (CourseProgressSnapshot courseProgress in studyProgress)
				{
					if (courseProgress == null
						|| !ownedSet.Contains(courseProgress.CourseId)
						|| !progressSet.Add(courseProgress.CourseId))
					{
						throw new ArgumentException("Study progress must contain unique entries for owned courses", nameof(studyProgress));
					}

					progress.Add(courseProgress);
				}

				if (progressSet.Count != ownedSet.Count)
				{
					throw new ArgumentException("Study progress must contain an entry for every owned course", nameof(studyProgress));
				}
			}

			_studyProgress = progress.AsReadOnly();
		}

		public IReadOnlyList<ContentId> OwnedCourseIds
		{
			get { return _ownedCourseIds; }
		}

		public IReadOnlyList<CourseProgressSnapshot> StudyProgress
		{
			get { return _studyProgress; }
		}

		public bool HasStudyProgress { get; }
	}
}