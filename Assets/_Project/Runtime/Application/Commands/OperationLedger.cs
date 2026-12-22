using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class OperationLedger
	{
		public const int DefaultCapacity = 256;

		private readonly Dictionary<Guid, CommandResult> _results = new Dictionary<Guid, CommandResult>();
		private readonly Queue<Guid> _order = new Queue<Guid>();
		private readonly GameState _state;
		private readonly int _capacity;

		public OperationLedger(int capacity = DefaultCapacity)
			: this(null, capacity)
		{
		}

		public OperationLedger(GameState state)
			: this(state, DefaultCapacity)
		{
		}

		private OperationLedger(GameState state, int capacity)
		{
			if (capacity < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 1");
			}

			_state = state;
			_capacity = capacity;
		}

		public int Count
		{
			get { return _results.Count; }
		}

		public bool TryGet(Guid operationId, out CommandResult result)
		{
			if (_results.TryGetValue(operationId, out result))
			{
				return true;
			}

			if (_state != null && _state.HasProcessedOperation(operationId))
			{
				result = CommandResult.Success(_state.Clock.TotalMinutes).AsReplay();

				return true;
			}

			result = default(CommandResult);

			return false;
		}

		public void Record(Guid operationId, CommandResult result)
		{
			if (operationId == Guid.Empty)
			{
				throw new ArgumentException("operationId must not be empty", nameof(operationId));
			}

			if (_results.ContainsKey(operationId))
			{
				return;
			}

			if (result.Succeeded && _state != null)
			{
				_state.RecordProcessedOperation(operationId);
			}

			_results.Add(operationId, result);
			_order.Enqueue(operationId);

			while (_order.Count > _capacity)
			{
				_results.Remove(_order.Dequeue());
			}
		}
	}
}
