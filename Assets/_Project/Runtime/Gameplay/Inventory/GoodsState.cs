using System;
using System.Collections.Generic;

namespace CareerXP
{
	public enum GoodsPurchaseResult
	{
		Purchased,
		AlreadyOwned,
		InsufficientFunds
	}

	public sealed class GoodsState
	{
		public const int BasisPointsPerComfortPoint = 10;
		public const int MaximumRestBonusBps = 1500;

		private readonly HashSet<ContentId> _ownedIds = new HashSet<ContentId>();
		private readonly List<ContentId> _ownedList = new List<ContentId>();

		public int OwnedCount
		{
			get { return _ownedList.Count; }
		}

		public int TotalComfort { get; private set; }

		public int RestBonusBps
		{
			get { return Math.Min(TotalComfort * BasisPointsPerComfortPoint, MaximumRestBonusBps); }
		}

		public bool Owns(ContentId goodsId)
		{
			return _ownedIds.Contains(goodsId);
		}

		public GoodsPurchaseResult Purchase(GoodsDefinition goods, Wallet wallet, out long moneyDeltaMinor)
		{
			if (goods == null)
			{
				throw new ArgumentNullException(nameof(goods));
			}

			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;

			if (_ownedIds.Contains(goods.Id))
			{
				return GoodsPurchaseResult.AlreadyOwned;
			}

			if (!wallet.Balance.TrySubtract(Money.FromCents(goods.PriceMinor), out Money finalBalance))
			{
				return GoodsPurchaseResult.InsufficientFunds;
			}

			wallet.Restore(finalBalance);
			Add(goods);
			moneyDeltaMinor = -goods.PriceMinor;

			return GoodsPurchaseResult.Purchased;
		}

		public GoodsSnapshot Capture()
		{
			return new GoodsSnapshot(_ownedList);
		}

		public void Restore(GoodsSnapshot snapshot, ContentCatalog<GoodsDefinition> catalog)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			List<GoodsDefinition> restored = new List<GoodsDefinition>(snapshot.OwnedGoodsIds.Count);

			foreach (ContentId goodsId in snapshot.OwnedGoodsIds)
			{
				if (!catalog.TryGet(goodsId, out GoodsDefinition goods))
				{
					throw new ArgumentException("Goods snapshot refers to unknown goods " + goodsId.Value, nameof(snapshot));
				}

				restored.Add(goods);
			}

			_ownedIds.Clear();
			_ownedList.Clear();
			TotalComfort = 0;

			foreach (GoodsDefinition goods in restored)
			{
				Add(goods);
			}
		}

		private void Add(GoodsDefinition goods)
		{
			_ownedIds.Add(goods.Id);
			_ownedList.Add(goods.Id);
			TotalComfort += goods.Comfort;
		}
	}
}
