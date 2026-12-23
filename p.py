import sys
def edit(p,pairs):
    b=open(p,encoding='utf-8',newline='').read(); nl='\r\n' if '\r\n' in b else '\n'; t=b.replace('\r\n','\n')
    for a,c in pairs:
        assert t.count(a)==1,(a[:70],t.count(a)); t=t.replace(a,c)
    open(p,'w',encoding='utf-8',newline='').write(t.replace('\n',nl))
edit('Assets/_Project/Runtime/Presentation/Screens/RoomOptionBuilder.cs',[('''			IReadOnlyList<RoomOption> work = GetWork(projection);

			if (work.Count > 0 && work[0].IsAvailable)
''','''			IReadOnlyList<RoomOption> work = GetWork(projection);
			RoomOption goalStep = GetGoalStep(projection);

			if (goalStep != null)
			{
				return goalStep;
			}

			if (work.Count > 0 && work[0].IsAvailable)
'''),('''		private static RoomOption GetFirstAvailable(''','''		private static RoomOption GetGoalStep(GameSessionProjection projection)
		{
			CareerRankProjection next = projection.CareerWork?.NextRank;

			if (next == null || !next.XpRequirementMet)
			{
				return null;
			}

			if (!next.RequiredCourseCompleted && next.RequiredCourseId.HasValue)
			{
				RoomOption course = GetCourseStep(projection, next.RequiredCourseId.Value);

				if (course != null)
				{
					return course;
				}
			}

			return next.PcRatingRequirementMet ? null : GetPartStep(projection);
		}

		private static RoomOption GetCourseStep(GameSessionProjection projection, ContentId requiredCourseId)
		{
			string nameKey = null;

			if (projection.Learning != null)
			{
				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					if (course.Id == requiredCourseId)
					{
						nameKey = course.NameKey;
					}
				}
			}

			IReadOnlyList<RoomOption> study = GetStudy(projection);
			int remaining = study.Count;

			while (nameKey != null && remaining-- > 0)
			{
				LearningCourseProjection target = null;

				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					if (course.NameKey == nameKey)
					{
						target = course;
					}
				}

				if (target == null || target.IsCompleted)
				{
					return null;
				}

				foreach (RoomOption option in study)
				{
					if (option.Id == target.Id && option.IsAvailable)
					{
						return option;
					}
				}

				nameKey = target.PrerequisiteNameKey;
			}

			return null;
		}

		private static RoomOption GetPartStep(GameSessionProjection projection)
		{
			RoomOption best = null;

			foreach (RoomOption part in GetParts(projection))
			{
				if (part.IsAvailable && (best == null || IsBetterPart(part, best)))
				{
					best = part;
				}
			}

			return best;
		}

		private static bool IsBetterPart(RoomOption left, RoomOption right)
		{
			decimal leftValue = (decimal)(left.RatingAfter - left.RatingBefore) * -right.MoneyDeltaMinor;
			decimal rightValue = (decimal)(right.RatingAfter - right.RatingBefore) * -left.MoneyDeltaMinor;

			return leftValue > rightValue;
		}

		private static RoomOption GetFirstAvailable(''')])
