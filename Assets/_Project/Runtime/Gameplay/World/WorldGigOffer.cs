using System;

namespace CareerXP
{
	public sealed class WorldGigOffer
	{
		public WorldGigOffer(GigDefinition gig, WorldTopic? topic, int demandBps, bool isVacancy)
		{
			Gig = gig ?? throw new ArgumentNullException(nameof(gig));
			Topic = topic;
			DemandBps = demandBps;
			IsVacancy = isVacancy;
		}

		public GigDefinition Gig { get; }

		public WorldTopic? Topic { get; }

		public int DemandBps { get; }

		public bool IsVacancy { get; }
	}
}
