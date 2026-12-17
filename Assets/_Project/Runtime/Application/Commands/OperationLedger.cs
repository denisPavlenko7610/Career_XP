using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class OperationLedger
	{
		public const int DefaultCapacity = 256;

		private readonly Dictionary<Guid, CommandResult> _results = new Dictionary<Guid, CommandResult>();
		private readonly Queue<Guid> _order = new Queue<Guid>();
		private readonly int _capacity;

		public OperationLedger(int capacity = DefaultCapacity)
		{
			if (capacity < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 1");
			}

			_capacity = capacity;
		}

		public int Count
		{
			get { return _results.Count; }
		}

		public bool TryGet(Guid operationId, out CommandResult result)
		{
			return _results.TryGetValue(operationId, out result);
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

			_results.Add(operationId, result);
			_order.Enqueue(operationId);

			while (_order.Count > _capacity)
			{
				_results.Remove(_order.Dequeue());
			}
		}
	}
}
