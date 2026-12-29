using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

		private static SoftwareLicenseProjection CreateLicense(
			ContentId id,
			string nameKey,
			long priceMinor,
			bool isOwned,
			bool canPurchase,
			IEnumerable<SoftwareGigProjection> relatedGigs)
		{
			ConstructorInfo constructor = typeof(SoftwareLicenseProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(ContentId),
					typeof(string),
					typeof(long),
					typeof(bool),
					typeof(bool),
					typeof(IEnumerable<SoftwareGigProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "SoftwareLicenseProjection constructor was not found");

			return (SoftwareLicenseProjection)constructor.Invoke(new object[]
			{
				id,
				nameKey,
				priceMinor,
				isOwned,
				canPurchase,
				relatedGigs
			});
		}

		private static TException AssertLicenseConstructorThrows<TException>(
			ContentId id,
			string nameKey,
			long priceMinor,
			bool isOwned,
			bool canPurchase,
			IEnumerable<SoftwareGigProjection> relatedGigs)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateLicense(id, nameKey, priceMinor, isOwned, canPurchase, relatedGigs));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new SoftwarePurchaseCommandHandler(null, null));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullSoftware_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new SoftwarePurchaseCommandHandler(state, null));

			Assert.AreEqual("software", exception.ParamName);
		}

		[Test]
		public void SoftwareLicenseProjection_ValidValues_ProjectsValues()
		{
			ContentId id = ContentId.Create("classic.software.editor");
			SoftwareLicenseProjection license = CreateLicense(
				id,
				"software.editor.name",
				125,
				false,
				true,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual(id, license.Id);
			Assert.AreEqual("software.editor.name", license.NameKey);
			Assert.AreEqual(125, license.PriceMinor);
			Assert.IsFalse(license.IsOwned);
			Assert.IsTrue(license.CanPurchase);
			Assert.IsEmpty(license.RelatedGigs);
		}

		[Test]
		public void SoftwareLicenseProjection_ZeroPrice_ProjectsBoundaryValue()
		{
			SoftwareLicenseProjection license = CreateLicense(
				ContentId.Create("classic.software.editor"),
				"software.editor.name",
				0,
				false,
				false,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual(0, license.PriceMinor);
		}

		[Test]
		public void SoftwareLicenseProjection_InvalidId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertLicenseConstructorThrows<ArgumentException>(
				default(ContentId),
				"software.editor.name",
				0,
				false,
				false,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual("id", exception.ParamName);
			StringAssert.StartsWith("id must be valid", exception.Message);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void SoftwareLicenseProjection_InvalidNameKey_ThrowsArgumentException(string nameKey)
		{
			ArgumentException exception = AssertLicenseConstructorThrows<ArgumentException>(
				ContentId.Create("classic.software.editor"),
				nameKey,
				0,
				false,
				false,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual("nameKey", exception.ParamName);
			StringAssert.StartsWith("nameKey is required", exception.Message);
		}

		[Test]
		public void SoftwareLicenseProjection_NegativePrice_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertLicenseConstructorThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.software.editor"),
				"software.editor.name",
				-1,
				false,
				false,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual("priceMinor", exception.ParamName);
		}

		[Test]
		public void SoftwareLicenseProjection_OwnedAndPurchasable_ThrowsArgumentException()
		{
			ArgumentException exception = AssertLicenseConstructorThrows<ArgumentException>(
				ContentId.Create("classic.software.editor"),
				"software.editor.name",
				0,
				true,
				true,
				Array.Empty<SoftwareGigProjection>());

			Assert.AreEqual("canPurchase", exception.ParamName);
			StringAssert.StartsWith("An owned license cannot be purchased", exception.Message);
		}

		[Test]
		public void SoftwareLicenseProjection_NullRelatedGigs_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertLicenseConstructorThrows<ArgumentNullException>(
				ContentId.Create("classic.software.editor"),
				"software.editor.name",
				0,
				false,
				false,
				null);

			Assert.AreEqual("relatedGigs", exception.ParamName);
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

			Assert.AreEqual(8, catalog.Software.Count);
		}

		[Test]
		public void SoftwareProjectionQueryService_Constructor_NullState_ThrowsArgumentNullException()
		{
			ContentCatalog<SoftwareDefinition> software = new ContentCatalog<SoftwareDefinition>(Array.Empty<SoftwareDefinition>());
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new SoftwareProjectionQueryService(null, software, null));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void SoftwareProjectionQueryService_Constructor_NullSoftware_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 0);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new SoftwareProjectionQueryService(state, null, null));

			Assert.AreEqual("software", exception.ParamName);
		}

		[Test]
		public void SoftwareProjectionQueryService_Constructor_NullCareerWork_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 0);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new SoftwareProjectionQueryService(state, catalog.Software, null));

			Assert.AreEqual("careerWork", exception.ParamName);
		}

		[Test]
		public void SoftwareProjectionQueryService_GetProjection_WithoutSoftwareState_ThrowsInvalidOperationException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = GameState.StartNew(
				new StartingConfig(0, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				73);
			CareerWorkProjection careerWork = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs).GetProjection();
			SoftwareProjectionQueryService query = new SoftwareProjectionQueryService(state, catalog.Software, careerWork);
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => query.GetProjection());

			Assert.AreEqual("The game state has no software state", exception.Message);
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