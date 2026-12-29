using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GameSessionProjection
	{
		private readonly IReadOnlyList<ActionQueryResult> _actions;

		internal GameSessionProjection(
			GameSnapshot snapshot,
			IReadOnlyList<ActionQueryResult> actions,
			BankProjection bank,
			CareerWorkProjection careerWork = null,
			PcEquipmentProjection pcEquipment = null,
			SoftwareProjection software = null,
			LearningProjection learning = null,
			FoodRestProjection foodRest = null,
			TournamentProjection tournaments = null,
			PropertyProjection property = null,
			BusinessProjection business = null,
			WorldProjection world = null,
			GoodsProjection goods = null)
		{
			if (snapshot.SessionId == Guid.Empty)
			{
				throw new ArgumentException("A session projection requires an active session id", nameof(snapshot));
			}

			if (actions == null)
			{
				throw new ArgumentNullException(nameof(actions));
			}

			Snapshot = snapshot;
			Bank = bank ?? throw new ArgumentNullException(nameof(bank));
			CareerWork = careerWork;
			PcEquipment = pcEquipment;
			Software = software;
			Learning = learning;
			FoodRest = foodRest;
			Tournaments = tournaments;
			Property = property;
			Business = business;
			World = world;
			Goods = goods;
			List<ActionQueryResult> copy = new List<ActionQueryResult>(actions);
			_actions = copy.AsReadOnly();
		}

		public GameSnapshot Snapshot { get; }

		public BankProjection Bank { get; }

		public CareerWorkProjection CareerWork { get; }

		public PcEquipmentProjection PcEquipment { get; }

		public SoftwareProjection Software { get; }

		public LearningProjection Learning { get; }

		public FoodRestProjection FoodRest { get; }

		public TournamentProjection Tournaments { get; }

		public PropertyProjection Property { get; }

		public BusinessProjection Business { get; }

		public WorldProjection World { get; }

		public GoodsProjection Goods { get; }

		public Guid SessionId
		{
			get { return Snapshot.SessionId; }
		}

		public long Revision
		{
			get { return Snapshot.Revision; }
		}

		public IReadOnlyList<ActionQueryResult> Actions
		{
			get { return _actions; }
		}
	}
}