using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportTravelTests
	{
		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static ClassicCatalog LoadCatalog()
		{
			return new ClassicCatalogLoader(Read).Load();
		}

		private static GameState CreateState()
		{
			return GameState.StartNew(
				new StartingConfig(200000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				1);
		}

		private static ContentId Id(string value)
		{
			return ContentId.Create(value);
		}

		private static ActionDefinition CreateAction(string id, int durationMinutes, bool requiresTravel)
		{
			ContentId actionId = Id(id);

			return new ActionDefinition(
				actionId,
				actionId.Value + ".name",
				durationMinutes,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0, 0),
				0,
				"always",
				requiresTravel);
		}

		[Test]
		public void Handle_OnSiteGigWithActiveTransport_RoundsUpAndPreservesVehicle()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ContentId transportId = Id("classic.transport.01");
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.02"));
			Assert.IsTrue(state.Transport.SetActiveTransport(transportId, catalog.Transports));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports);
			CareerWorkProjection projection = new CareerWorkProjectionQueryService(
				state,
				catalog.Ranks,
				catalog.Gigs,
				catalog.Transports).GetProjection();
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = handler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(58, projection.Gigs[1].DurationMinutes);
			Assert.AreEqual(58, state.Clock.TotalMinutes - minuteBefore);
			Assert.AreEqual(gig.RewardMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(gig.RewardXp, result.XpDelta);
			Assert.AreEqual(transportId, state.Transport.ActiveTransportId.Value);
		}

		[Test]
		public void Handle_RemoteGigWithActiveTransport_UsesOriginalDuration()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.01"));
			Assert.IsTrue(state.Transport.SetActiveTransport(Id("classic.transport.10"), catalog.Transports));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports);
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = handler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(gig.DurationMinutes, state.Clock.TotalMinutes - minuteBefore);
		}

		[Test]
		public void PreviewAndHandle_TravelActionUseSameEffectiveDuration()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ContentId actionId = Id("test.action.onsite");
			ActionDefinition action = CreateAction(actionId.Value, 60, true);
			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(new[] { action });
			Assert.IsTrue(state.Transport.SetActiveTransport(Id("classic.transport.01"), catalog.Transports));
			ActionQueryService queries = new ActionQueryService(state, actions, transports: catalog.Transports);
			ActionForecast forecast = queries.Preview(actionId);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(58, forecast.After.TotalMinutes - forecast.Before.TotalMinutes);

			CommandResult result = new ActionCommandHandler(
				state,
				actions,
				transports: catalog.Transports).Handle(new PerformActionCommand(actionId, 58, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(forecast.After.TotalMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(Id("classic.transport.01"), state.Transport.ActiveTransportId.Value);
		}

		[Test]
		public void Preview_SleepAndRemoteWorkAreNotAcceleratedByTransport()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState withTransport = CreateState();
			GameState withoutTransport = CreateState();
			Assert.IsTrue(withTransport.Transport.SetActiveTransport(Id("classic.transport.10"), catalog.Transports));
			ActionQueryService withTransportQueries = new ActionQueryService(
				withTransport,
				catalog.Actions,
				catalog.Rest,
				catalog.Housing,
				catalog.Transports);
			ActionQueryService withoutTransportQueries = new ActionQueryService(
				withoutTransport,
				catalog.Actions,
				catalog.Rest,
				catalog.Housing,
				catalog.Transports);
			ActionForecast sleepWithTransport = withTransportQueries.Preview(Id("classic.rest.2"));
			ActionForecast sleepWithoutTransport = withoutTransportQueries.Preview(Id("classic.rest.2"));
			ActionForecast workWithTransport = withTransportQueries.Preview(Id("classic.action.work_1"));
			ActionForecast workWithoutTransport = withoutTransportQueries.Preview(Id("classic.action.work_1"));

			Assert.IsTrue(sleepWithTransport.Succeeded);
			Assert.IsTrue(sleepWithoutTransport.Succeeded);
			Assert.IsTrue(workWithTransport.Succeeded);
			Assert.IsTrue(workWithoutTransport.Succeeded);
			Assert.AreEqual(
				sleepWithoutTransport.After.TotalMinutes - sleepWithoutTransport.Before.TotalMinutes,
				sleepWithTransport.After.TotalMinutes - sleepWithTransport.Before.TotalMinutes);
			Assert.AreEqual(
				workWithoutTransport.After.TotalMinutes - workWithoutTransport.Before.TotalMinutes,
				workWithTransport.After.TotalMinutes - workWithTransport.Before.TotalMinutes);
		}

		[Test]
		public void TravelDuration_FullReductionKeepsMinimumOneMinute()
		{
			GameState state = CreateState();
			ContentId transportId = Id("test.transport.full_reduction");
			ContentCatalog<TransportDefinition> transports = new ContentCatalog<TransportDefinition>(new[]
			{
				new TransportDefinition(transportId, "test.transport.full_reduction.name", 100, 10000, 4000, 1)
			});
			ActionDefinition action = CreateAction("test.action.one_minute", 1, true);
			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(new[] { action });
			Assert.IsTrue(state.Transport.SetActiveTransport(transportId, transports));
			ActionForecast forecast = new ActionQueryService(state, actions, transports: transports).Preview(action.Id);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(1, forecast.After.TotalMinutes - forecast.Before.TotalMinutes);
		}

		[Test]
		public void Handle_TravelActionSubmittedWithBaseDuration_IsRefusedWithoutMutation()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ContentId actionId = Id("test.action.onsite");
			ActionDefinition action = CreateAction(actionId.Value, 60, true);
			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(new[] { action });
			Assert.IsTrue(state.Transport.SetActiveTransport(Id("classic.transport.01"), catalog.Transports));
			long moneyBefore = state.Character.MoneyMinor;
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = new ActionCommandHandler(
				state,
				actions,
				transports: catalog.Transports).Handle(new PerformActionCommand(actionId, 60, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidDuration, result.Status);
			Assert.AreEqual(minuteBefore, state.Clock.TotalMinutes);
			Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
			Assert.AreEqual(Id("classic.transport.01"), state.Transport.ActiveTransportId.Value);
		}
	}
}