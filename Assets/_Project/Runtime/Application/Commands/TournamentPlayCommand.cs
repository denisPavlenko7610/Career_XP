using System;
using System.Collections.Generic;

namespace CareerXP
{
	public readonly struct TournamentPlayCommand
	{
		private readonly IReadOnlyList<TournamentAnswer> _answers;

		public TournamentPlayCommand(ContentId tournamentId, IReadOnlyList<TournamentAnswer> answers, Guid operationId, bool isPractice = false)
		{
			TournamentId = tournamentId;
			OperationId = operationId;
			IsPractice = isPractice;
			_answers = answers == null ? null : new List<TournamentAnswer>(answers).AsReadOnly();
		}

		public ContentId TournamentId { get; }

		public Guid OperationId { get; }

		public bool IsPractice { get; }

		public IReadOnlyList<TournamentAnswer> Answers
		{
			get { return _answers; }
		}
	}
}