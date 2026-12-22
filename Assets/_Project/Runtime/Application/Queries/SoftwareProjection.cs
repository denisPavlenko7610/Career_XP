using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class SoftwareProjection
	{
		private readonly IReadOnlyList<SoftwareLicenseProjection> _licenses;

		internal SoftwareProjection(long balanceMinor, IEnumerable<SoftwareLicenseProjection> licenses)
		{
			if (balanceMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(balanceMinor));
			}

			if (licenses == null)
			{
				throw new ArgumentNullException(nameof(licenses));
			}

			BalanceMinor = balanceMinor;
			_licenses = new List<SoftwareLicenseProjection>(licenses).AsReadOnly();
		}

		public long BalanceMinor { get; }

		public IReadOnlyList<SoftwareLicenseProjection> Licenses
		{
			get { return _licenses; }
		}
	}

	public sealed class SoftwareLicenseProjection
	{
		private readonly IReadOnlyList<SoftwareGigProjection> _relatedGigs;

		internal SoftwareLicenseProjection(
			ContentId id,
			string nameKey,
			long priceMinor,
			bool isOwned,
			bool canPurchase,
			IEnumerable<SoftwareGigProjection> relatedGigs)
		{
			if (!id.IsValid)
			{
				throw new ArgumentException("id must be valid", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(nameKey))
			{
				throw new ArgumentException("nameKey is required", nameof(nameKey));
			}

			if (priceMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(priceMinor));
			}

			if (isOwned && canPurchase)
			{
				throw new ArgumentException("An owned license cannot be purchased", nameof(canPurchase));
			}

			if (relatedGigs == null)
			{
				throw new ArgumentNullException(nameof(relatedGigs));
			}

			Id = id;
			NameKey = nameKey;
			PriceMinor = priceMinor;
			IsOwned = isOwned;
			CanPurchase = canPurchase;
			_relatedGigs = new List<SoftwareGigProjection>(relatedGigs).AsReadOnly();
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long PriceMinor { get; }

		public bool IsOwned { get; }

		public bool CanPurchase { get; }

		public IReadOnlyList<SoftwareGigProjection> RelatedGigs
		{
			get { return _relatedGigs; }
		}
	}

	public sealed class SoftwareGigProjection
	{
		internal SoftwareGigProjection(ContentId id, string nameKey, bool isAvailable, RequirementFailure failure)
		{
			if (!id.IsValid)
			{
				throw new ArgumentException("id must be valid", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(nameKey))
			{
				throw new ArgumentException("nameKey is required", nameof(nameKey));
			}

			Id = id;
			NameKey = nameKey;
			IsAvailable = isAvailable;
			Failure = failure;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}
}