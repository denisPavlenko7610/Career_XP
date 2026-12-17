using System;

namespace CareerXP
{
	public readonly struct SaveResult<TData> where TData : class
	{
		private SaveResult(SaveStatus status, TData data)
		{
			Status = status;
			Data = data;
		}

		public SaveStatus Status { get; }

		public TData Data { get; }

		public bool Succeeded
		{
			get { return Status == SaveStatus.Succeeded; }
		}

		public static SaveResult<TData> Success(TData data)
		{
			return new SaveResult<TData>(SaveStatus.Succeeded, data);
		}

		public static SaveResult<TData> Failure(SaveStatus status)
		{
			if (status == SaveStatus.Succeeded)
			{
				throw new ArgumentOutOfRangeException(nameof(status));
			}

			return new SaveResult<TData>(status, null);
		}
	}
}