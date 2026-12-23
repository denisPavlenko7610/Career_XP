using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameStateSnapshotTests
	{
		private static GameStateSnapshot CreateSnapshot(IReadOnlyCollection<Guid> processedOperationIds)
		{
			CharacterSnapshot character = new CharacterSnapshot(Money.Zero, 0, 0, 80, 0, 85);

			return new GameStateSnapshot(character, 0, 1, processedOperationIds: processedOperationIds);
		}

		[Test]
		public void Constructor_NullProcessedOperationIds_CreatesSnapshotWithoutOperations()
		{
			GameStateSnapshot snapshot = CreateSnapshot(null);

			Assert.IsEmpty(snapshot.ProcessedOperationIds);
		}

		[Test]
		public void Constructor_EmptyProcessedOperationIds_AcceptsBoundary()
		{
			GameStateSnapshot snapshot = CreateSnapshot(new Guid[0]);

			Assert.IsEmpty(snapshot.ProcessedOperationIds);
		}

		[Test]
		public void Constructor_ValidProcessedOperationIds_PreservesIds()
		{
			Guid firstOperationId = Guid.NewGuid();
			Guid secondOperationId = Guid.NewGuid();
			GameStateSnapshot snapshot = CreateSnapshot(new[] { firstOperationId, secondOperationId });

			CollectionAssert.AreEqual(new[] { firstOperationId, secondOperationId }, snapshot.ProcessedOperationIds);
		}

		[Test]
		public void Constructor_EmptyProcessedOperationId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => CreateSnapshot(new[] { Guid.Empty }));

			Assert.AreEqual("processedOperationIds", exception.ParamName);
			StringAssert.StartsWith("Processed operation ids must be unique and non-empty", exception.Message);
		}

		[Test]
		public void Constructor_DuplicateProcessedOperationId_ThrowsArgumentException()
		{
			Guid operationId = Guid.NewGuid();

			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => CreateSnapshot(new[] { operationId, operationId }));

			Assert.AreEqual("processedOperationIds", exception.ParamName);
			StringAssert.StartsWith("Processed operation ids must be unique and non-empty", exception.Message);
		}
	}
}