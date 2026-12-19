using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SoftwarePurchaseTests
	{
		private sealed class GameDataSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));
			}
		}

		private static ClassicCatalog LoadCatalog()
		{
			GameDataSource source = new GameDataSource();
			ClassicCatalogProvider provider = new ClassicCatalogProvider(source);
			provider.LoadAsync().GetAwaiter().GetResult();

			return provider.Catalog;
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor)
		{
			SoftwareState software = new SoftwareState(catalog.Software);
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73, software: software);
		}

		private static CareerGigProjection FindGig(CareerWorkProjection projection, ContentId gigId)
		{
			foreach (CareerGigProjection gig in projection.Gigs)
			{
				if (gig.Id == gigId)
				{
					return gig;
				}
			}

			return null;
		}

		private static SoftwareLicenseProjection FindLicense(SoftwareProjection projection, ContentId softwareId)
		{
			foreach (SoftwareLicenseProjection license in projection.Licenses)
			{
				if (license.Id == softwareId)
				{
					return license;
				}
			}

			return null;
		}

		[Test]
		public void Handle_ExactFunds_PurchasesLicenseOnce()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameState state = CreateState(catalog, software.PriceMinor);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			Guid operationId = Guid.NewGuid();
			SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(software.Id, operationId);

			CommandResult result = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(-software.PriceMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsTrue(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(1, state.Software.OwnedCount);
			FinancialTransactionSnapshot entry = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), entry.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, entry.Type);
			Assert.AreEqual(-software.PriceMinor, entry.WalletDeltaCents);

			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.Software.OwnedCount);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_OneCentShort_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameState state = CreateState(catalog, software.PriceMinor - 1);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);

			CommandResult result = handler.Handle(new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(software.PriceMinor - 1, state.Character.MoneyMinor);
			Assert.IsFalse(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(0, state.Software.OwnedCount);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_AlreadyOwnedLicense_RefusesSecondCharge()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameState state = CreateState(catalog, software.PriceMinor * 2);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);

			CommandResult first = handler.Handle(new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));
			CommandResult second = handler.Handle(new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));

			Assert.IsTrue(first.Succeeded);
			Assert.AreEqual(CommandStatus.SoftwareAlreadyOwned, second.Status);
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.Software.OwnedCount);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_UnknownLicense_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 10000);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			ContentId unknownId = ContentId.Create("classic.software.unknown");

			CommandResult result = handler.Handle(new SoftwarePurchaseCommand(unknownId, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownSoftware, result.Status);
			Assert.AreEqual(10000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Software.OwnedCount);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void PurchasedLicense_UnlocksAnActionInEveryCategory()
		{
			ClassicCatalog catalog = LoadCatalog();

			foreach (SoftwareDefinition software in catalog.Software.All)
			{
				GigDefinition matchingGig = null;

				foreach (GigDefinition gig in catalog.Gigs.All)
				{
					if (gig.RequiredSoftwareId.HasValue && gig.RequiredSoftwareId.Value == software.Id)
					{
						matchingGig = gig;
						break;
					}
				}

				Assert.IsNotNull(matchingGig, software.Category.ToString());
				GameState state = CreateState(catalog, 100000);
				state.Career.Restore(new CareerProgressionSnapshot(matchingGig.RequiredRankId, new ContentId[0], 0));
				CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);
				CareerGigProjection beforePurchase = FindGig(query.GetProjection(), matchingGig.Id);

				Assert.IsFalse(beforePurchase.IsAvailable, software.Id.Value);
				Assert.AreEqual(RequirementFailure.SoftwareMissing, beforePurchase.Failure, software.Id.Value);

				SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
				CommandResult purchase = handler.Handle(new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));
				CareerGigProjection afterPurchase = FindGig(query.GetProjection(), matchingGig.Id);

				Assert.IsTrue(purchase.Succeeded, software.Id.Value);
				Assert.IsTrue(afterPurchase.IsAvailable, software.Id.Value);
			}

			Assert.AreEqual(5, catalog.Software.Count);
		}

		[Test]
		public void Projection_ShowsPurchaseAndLinkedOrderAvailabilityBeforeAndAfterPurchase()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameState state = CreateState(catalog, software.PriceMinor);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 0));
			CareerWorkProjectionQueryService careerQuery = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);
			SoftwareProjectionQueryService softwareQuery = new SoftwareProjectionQueryService(
				state,
				catalog.Software,
				careerQuery.GetProjection());
			SoftwareLicenseProjection beforePurchase = FindLicense(softwareQuery.GetProjection(), software.Id);

			Assert.IsNotNull(beforePurchase);
			Assert.IsFalse(beforePurchase.IsOwned);
			Assert.IsTrue(beforePurchase.CanPurchase);
			Assert.AreEqual(2, beforePurchase.RelatedGigs.Count);

			foreach (SoftwareGigProjection gig in beforePurchase.RelatedGigs)
			{
				Assert.IsFalse(gig.IsAvailable, gig.Id.Value);
			}

			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			CommandResult purchase = handler.Handle(new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));
			CareerWorkProjection updatedCareerWork = careerQuery.GetProjection();
			SoftwareProjectionQueryService updatedQuery = new SoftwareProjectionQueryService(state, catalog.Software, updatedCareerWork);
			SoftwareLicenseProjection afterPurchase = FindLicense(updatedQuery.GetProjection(), software.Id);

			Assert.IsTrue(purchase.Succeeded);
			Assert.IsTrue(afterPurchase.IsOwned);
			Assert.IsFalse(afterPurchase.CanPurchase);

			foreach (SoftwareGigProjection gig in afterPurchase.RelatedGigs)
			{
				Assert.IsTrue(gig.IsAvailable, gig.Id.Value);
			}
		}

		[Test]
		public void Projection_OneCentShort_DisablesPurchaseWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameState state = CreateState(catalog, software.PriceMinor - 1);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 0));
			CareerWorkProjection careerWork = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs).GetProjection();
			SoftwareProjectionQueryService query = new SoftwareProjectionQueryService(state, catalog.Software, careerWork);
			SoftwareLicenseProjection license = FindLicense(query.GetProjection(), software.Id);

			Assert.IsFalse(license.IsOwned);
			Assert.IsFalse(license.CanPurchase);
			Assert.AreEqual(software.PriceMinor - 1, state.Character.MoneyMinor);
		}

		[Test]
		public async Task SuccessfulPurchase_AutosavesAndRestoresLicense()
		{
			ClassicCatalog catalog = LoadCatalog();
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.graphics"));
			GameState state = CreateState(catalog, 50000);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			InMemorySavePort storage = new InMemorySavePort();
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(storage);
			AutoSaveCommandService saveService = new AutoSaveCommandService(savePort);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);

			AutoSaveCommandResult result = await saveService.HandleAsync(
				session,
				handler,
				new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();
			GameDataSource source = new GameDataSource();
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));
			GameSessionState restored = await factory.RestoreAsync(loaded.Data);

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			CollectionAssert.Contains(loaded.Data.Software.OwnedSoftwareIds, software.Id);
			Assert.IsTrue(restored.State.Software.HasSoftware(software.Id));
			CareerWorkProjection careerWork = new CareerWorkProjectionQueryService(
				restored.State,
				catalog.Ranks,
				catalog.Gigs).GetProjection();
			SoftwareProjection projection = new SoftwareProjectionQueryService(
				restored.State,
				catalog.Software,
				careerWork).GetProjection();
			SoftwareLicenseProjection restoredLicense = FindLicense(projection, software.Id);

			Assert.IsTrue(restoredLicense.IsOwned);
			Assert.IsFalse(restoredLicense.CanPurchase);
		}

		[Test]
		public void SoftwareSnapshot_DuplicateIdsAreRejected()
		{
			ContentId softwareId = ContentId.Create("classic.software.ide");

			Assert.Throws<ArgumentException>(() => new SoftwareSnapshot(new[] { softwareId, softwareId }));
			Assert.Throws<ArgumentException>(() => new SoftwareSnapshot(new[] { default(ContentId) }));
		}
	}
}