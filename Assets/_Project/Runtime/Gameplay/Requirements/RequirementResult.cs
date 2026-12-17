namespace CareerXP
{
	public readonly struct RequirementResult
	{
		private RequirementResult(RequirementFailure reason, ContentId reference)
		{
			Reason = reason;
			Reference = reference;
		}

		public static RequirementResult Met
		{
			get { return default; }
		}

		public bool IsMet
		{
			get { return Reason == RequirementFailure.None; }
		}

		public RequirementFailure Reason { get; }

		public ContentId Reference { get; }

		public static RequirementResult Fail(RequirementFailure reason, ContentId reference = default)
		{
			return new RequirementResult(reason, reference);
		}
	}
}
