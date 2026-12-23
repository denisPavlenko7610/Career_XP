using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SoftwareStateTests
	{
		private static SoftwareDefinition CreateSoftware(long priceMinor = 100)
		{
			return new SoftwareDefinition(
				ContentId.Create("test.software"),
				"test.software.name",
				SoftwareCategory.Ide,
				priceMinor);
		}

		private static SoftwareState CreateState(SoftwareDefinition software)
		{
			return new SoftwareState(new ContentCatalog<SoftwareDefinition>(new[] { software }));
		}

		[Test]
		public void Constructor_NullCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => new SoftwareState(null));

			Assert.AreEqual("catalog", exception.ParamName);
		}

		[Test]
		public void Purchase_NullWallet_ThrowsArgumentNullException()
		{
			SoftwareDefinition software = CreateSoftware();
			SoftwareState state = CreateState(software);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => state.Purchase(software.Id, null, out long moneyDeltaMinor));

			Assert.AreEqual("wallet", exception.ParamName);
			Assert.IsFalse(state.HasSoftware(software.Id));
			Assert.AreEqual(0, state.OwnedCount);
		}

		[Test]
		public void Purchase_ExactFunds_PurchasesSoftware()
		{
			SoftwareDefinition software = CreateSoftware();
			SoftwareState state = CreateState(software);
			Wallet wallet = new Wallet(Money.FromCents(software.PriceMinor));

			SoftwarePurchaseResult result = state.Purchase(software.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(SoftwarePurchaseResult.Purchased, result);
			Assert.AreEqual(-software.PriceMinor, moneyDeltaMinor);
			Assert.AreEqual(0, wallet.Balance.Cents);
			Assert.IsTrue(state.HasSoftware(software.Id));
			Assert.AreEqual(1, state.OwnedCount);
			CollectionAssert.AreEqual(new[] { software.Id }, state.OwnedSoftwareIds);
		}

		[Test]
		public void Purchase_OneCentShort_RefusesWithoutChangingState()
		{
			SoftwareDefinition software = CreateSoftware();
			SoftwareState state = CreateState(software);
			Wallet wallet = new Wallet(Money.FromCents(software.PriceMinor - 1));

			SoftwarePurchaseResult result = state.Purchase(software.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(SoftwarePurchaseResult.InsufficientFunds, result);
			Assert.AreEqual(0, moneyDeltaMinor);
			Assert.AreEqual(software.PriceMinor - 1, wallet.Balance.Cents);
			Assert.IsFalse(state.HasSoftware(software.Id));
			Assert.AreEqual(0, state.OwnedCount);
			Assert.IsEmpty(state.OwnedSoftwareIds);
		}
	}
}