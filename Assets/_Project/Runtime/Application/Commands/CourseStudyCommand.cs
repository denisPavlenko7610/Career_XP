using System;

namespace CareerXP
{
	public readonly struct CourseStudyCommand
	{
		public CourseStudyCommand(ContentId courseId, Guid operationId)
		{
			CourseId = courseId;
			OperationId = operationId;
		}

		public ContentId CourseId { get; }

		public Guid OperationId { get; }
	}
}