using System;

namespace CareerXP
{
	public readonly struct GoodsPurchaseCommand
	{
		public GoodsPurchaseCommand(ContentId goodsId, Guid operationId)
		{
			GoodsId = goodsId;
			OperationId = operationId;
		}

		public ContentId GoodsId { get; }

		public Guid OperationId { get; }
	}
}
