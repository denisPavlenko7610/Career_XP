using System;

namespace CareerXP
{
	public readonly struct CoursePurchaseCommand
	{
		public CoursePurchaseCommand(ContentId courseId, Guid operationId)
		{
			CourseId = courseId;
			OperationId = operationId;
		}

		public ContentId CourseId { get; }

		public Guid OperationId { get; }
	}
}