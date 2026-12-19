using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public enum SoftwarePurchaseResult
	{
		Purchased,
		UnknownSoftware,
		AlreadyOwned,
		InsufficientFunds
	}

	public sealed class SoftwareState
	{
		private readonly ContentCatalog<SoftwareDefinition> _catalog;
		private readonly HashSet<ContentId> _ownedSoftwareIds = new HashSet<ContentId>();
		private readonly List<ContentId> _ownedSoftwareList = new List<ContentId>();
		private readonly ReadOnlyCollection<ContentId> _readOnlyOwnedSoftwareIds;

		public SoftwareState(ContentCatalog<SoftwareDefinition> catalog)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_readOnlyOwnedSoftwareIds = _ownedSoftwareList.AsReadOnly();
		}

		public IReadOnlyList<ContentId> OwnedSoftwareIds
		{
			get { return _readOnlyOwnedSoftwareIds; }
		}

		public int OwnedCount
		{
			get { return _ownedSoftwareIds.Count; }
		}

		public bool HasSoftware(ContentId softwareId)
		{
			return _ownedSoftwareIds.Contains(softwareId);
		}

		public SoftwarePurchaseResult Purchase(ContentId softwareId, Wallet wallet, out long moneyDeltaMinor)
		{
			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;

			if (!_catalog.TryGet(softwareId, out SoftwareDefinition software))
			{
				return SoftwarePurchaseResult.UnknownSoftware;
			}

			if (_ownedSoftwareIds.Contains(softwareId))
			{
				return SoftwarePurchaseResult.AlreadyOwned;
			}

			Money startingBalance = wallet.Balance;

			if (!startingBalance.TrySubtract(Money.FromCents(software.PriceMinor), out Money finalBalance))
			{
				return SoftwarePurchaseResult.InsufficientFunds;
			}

			_ownedSoftwareIds.Add(softwareId);
			_ownedSoftwareList.Add(softwareId);
			wallet.Restore(finalBalance);
			moneyDeltaMinor = finalBalance.Cents - startingBalance.Cents;

			return SoftwarePurchaseResult.Purchased;
		}

		public SoftwareSnapshot Capture()
		{
			return new SoftwareSnapshot(_ownedSoftwareList);
		}

		public void Restore(SoftwareSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			List<ContentId> restoredList = new List<ContentId>(snapshot.OwnedSoftwareIds.Count);

			foreach (ContentId softwareId in snapshot.OwnedSoftwareIds)
			{
				if (!_catalog.Contains(softwareId))
				{
					throw new ArgumentException("Software snapshot refers to unknown software " + softwareId.Value, nameof(snapshot));
				}

				restoredList.Add(softwareId);
			}

			_ownedSoftwareIds.Clear();
			_ownedSoftwareList.Clear();

			foreach (ContentId softwareId in restoredList)
			{
				_ownedSoftwareIds.Add(softwareId);
				_ownedSoftwareList.Add(softwareId);
			}
		}
	}
}