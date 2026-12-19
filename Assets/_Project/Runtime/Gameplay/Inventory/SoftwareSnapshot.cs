using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class SoftwareSnapshot
	{
		private readonly ReadOnlyCollection<ContentId> _ownedSoftwareIds;

		public SoftwareSnapshot(IEnumerable<ContentId> ownedSoftwareIds)
		{
			if (ownedSoftwareIds == null)
			{
				throw new ArgumentNullException(nameof(ownedSoftwareIds));
			}

			List<ContentId> owned = new List<ContentId>();
			HashSet<ContentId> ownedSet = new HashSet<ContentId>();

			foreach (ContentId softwareId in ownedSoftwareIds)
			{
				if (!softwareId.IsValid || !ownedSet.Add(softwareId))
				{
					throw new ArgumentException("Owned software ids must be unique valid ids", nameof(ownedSoftwareIds));
				}

				owned.Add(softwareId);
			}

			_ownedSoftwareIds = owned.AsReadOnly();
		}

		public IReadOnlyList<ContentId> OwnedSoftwareIds
		{
			get { return _ownedSoftwareIds; }
		}
	}
}