namespace CareerXP.Editor.Content
{
	public sealed class ContentIssue
	{
		public ContentIssue(string path, int line, string message)
		{
			Path = path;
			Line = line;
			Message = message;
		}

		public string Path { get; }

		public int Line { get; }

		public string Message { get; }

		public override string ToString()
		{
			if (Line > 0)
			{
				return Path + "(" + Line + "): " + Message;
			}

			return Path + ": " + Message;
		}
	}
}
