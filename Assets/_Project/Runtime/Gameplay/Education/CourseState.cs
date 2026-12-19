using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public enum CoursePurchaseResult
	{
		Purchased,
		UnknownCourse,
		AlreadyOwned,
		InsufficientFunds
	}

	public sealed class CourseState
	{
		private readonly ContentCatalog<CourseDefinition> _catalog;
		private readonly HashSet<ContentId> _ownedCourseIds = new HashSet<ContentId>();
		private readonly List<ContentId> _ownedCourseList = new List<ContentId>();
		private readonly Dictionary<ContentId, int> _remainingMinutesByCourseId = new Dictionary<ContentId, int>();
		private readonly ReadOnlyCollection<ContentId> _readOnlyOwnedCourseIds;

		public CourseState(ContentCatalog<CourseDefinition> catalog)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_readOnlyOwnedCourseIds = _ownedCourseList.AsReadOnly();
		}

		public IReadOnlyList<ContentId> OwnedCourseIds
		{
			get { return _readOnlyOwnedCourseIds; }
		}

		public int OwnedCount
		{
			get { return _ownedCourseIds.Count; }
		}

		public bool HasCourse(ContentId courseId)
		{
			return _ownedCourseIds.Contains(courseId);
		}

		public bool TryGetRemainingMinutes(ContentId courseId, out int remainingMinutes)
		{
			return _remainingMinutesByCourseId.TryGetValue(courseId, out remainingMinutes);
		}

		public void ConsumeStudyMinutes(ContentId courseId, int minutes)
		{
			if (!_remainingMinutesByCourseId.TryGetValue(courseId, out int remainingMinutes))
			{
				throw new InvalidOperationException("The course is not owned");
			}

			if (minutes <= 0 || minutes > remainingMinutes)
			{
				throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "Study minutes must be positive and not exceed the remaining course time");
			}

			_remainingMinutesByCourseId[courseId] = remainingMinutes - minutes;
		}

		public CoursePurchaseResult Purchase(ContentId courseId, Wallet wallet, out long moneyDeltaMinor)
		{
			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;

			if (!_catalog.TryGet(courseId, out CourseDefinition course))
			{

				return CoursePurchaseResult.UnknownCourse;
			}

			if (_ownedCourseIds.Contains(courseId))
			{

				return CoursePurchaseResult.AlreadyOwned;
			}

			Money startingBalance = wallet.Balance;

			if (!startingBalance.TrySubtract(Money.FromCents(course.CostMinor), out Money finalBalance))
			{

				return CoursePurchaseResult.InsufficientFunds;
			}

			_ownedCourseIds.Add(courseId);
			_ownedCourseList.Add(courseId);
			_remainingMinutesByCourseId.Add(courseId, course.DurationMinutes);
			wallet.Restore(finalBalance);
			moneyDeltaMinor = finalBalance.Cents - startingBalance.Cents;

			return CoursePurchaseResult.Purchased;
		}

		public CourseSnapshot Capture()
		{
			List<CourseProgressSnapshot> studyProgress = new List<CourseProgressSnapshot>(_ownedCourseList.Count);

			foreach (ContentId courseId in _ownedCourseList)
			{
				studyProgress.Add(new CourseProgressSnapshot(courseId, _remainingMinutesByCourseId[courseId]));
			}

			return new CourseSnapshot(_ownedCourseList, studyProgress);
		}

		public void Restore(CourseSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			List<ContentId> restoredList = new List<ContentId>(snapshot.OwnedCourseIds.Count);
			Dictionary<ContentId, int> restoredProgress = new Dictionary<ContentId, int>();

			foreach (ContentId courseId in snapshot.OwnedCourseIds)
			{
				if (!_catalog.TryGet(courseId, out CourseDefinition course))
				{
					throw new ArgumentException("Course snapshot refers to unknown course " + courseId.Value, nameof(snapshot));
				}

				restoredList.Add(courseId);
				restoredProgress.Add(
					courseId,
					snapshot.HasStudyProgress
						? GetRemainingMinutes(snapshot.StudyProgress, courseId)
						: course.DurationMinutes);
			}

			_ownedCourseIds.Clear();
			_ownedCourseList.Clear();
			_remainingMinutesByCourseId.Clear();

			foreach (ContentId courseId in restoredList)
			{
				_ownedCourseIds.Add(courseId);
				_ownedCourseList.Add(courseId);
				_remainingMinutesByCourseId.Add(courseId, restoredProgress[courseId]);
			}
		}

		private static int GetRemainingMinutes(IReadOnlyList<CourseProgressSnapshot> studyProgress, ContentId courseId)
		{
			foreach (CourseProgressSnapshot progress in studyProgress)
			{
				if (progress.CourseId == courseId)
				{
					return progress.RemainingMinutes;
				}
			}

			throw new ArgumentException("Course snapshot is missing study progress for " + courseId.Value, nameof(studyProgress));
		}
	}
}