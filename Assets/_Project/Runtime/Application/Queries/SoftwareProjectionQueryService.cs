using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class SoftwareProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<SoftwareDefinition> _software;
		private readonly CareerWorkProjection _careerWork;
		private readonly WorldMarket _market;

		public SoftwareProjectionQueryService(
			GameState state,
			ContentCatalog<SoftwareDefinition> software,
			CareerWorkProjection careerWork,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_software = software ?? throw new ArgumentNullException(nameof(software));
			_careerWork = careerWork ?? throw new ArgumentNullException(nameof(careerWork));
			_market = market;
		}

		public SoftwareProjection GetProjection()
		{
			if (_state.Software == null)
			{
				throw new InvalidOperationException("The game state has no software state");
			}

			List<SoftwareLicenseProjection> licenses = new List<SoftwareLicenseProjection>(_software.Count);

			foreach (SoftwareDefinition software in _software.All)
			{
				bool isOwned = _state.Software.HasSoftware(software.Id);
				List<SoftwareGigProjection> relatedGigs = new List<SoftwareGigProjection>();

				foreach (CareerGigProjection gig in _careerWork.Gigs)
				{
					if (gig.RequiredSoftwareId.HasValue && gig.RequiredSoftwareId.Value == software.Id)
					{
						relatedGigs.Add(new SoftwareGigProjection(gig.Id, gig.NameKey, gig.IsAvailable, gig.Failure));
					}
				}

				licenses.Add(new SoftwareLicenseProjection(
					software.Id,
					ItemEraNameResolver.Resolve(_market, software.Id, software.NameKey, _state.Clock.TotalMinutes),
					software.PriceMinor,
					isOwned,
					!isOwned && _state.Character.MoneyMinor >= software.PriceMinor,
					relatedGigs));
			}

			return new SoftwareProjection(_state.Character.MoneyMinor, licenses);
		}
	}
}