using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SoftwareProjectionTests
	{
		private static SoftwareProjection CreateProjection(long balanceMinor, IEnumerable<SoftwareLicenseProjection> licenses)
		{
			ConstructorInfo constructor = typeof(SoftwareProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(long),
					typeof(IEnumerable<SoftwareLicenseProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "SoftwareProjection constructor was not found");

			return (SoftwareProjection)constructor.Invoke(new object[] { balanceMinor, licenses });
		}

		private static TException AssertConstructorThrows<TException>(long balanceMinor, IEnumerable<SoftwareLicenseProjection> licenses)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(balanceMinor, licenses));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidBalanceAndLicenses_ProjectsValues()
		{
			SoftwareLicenseProjection[] licenses = Array.Empty<SoftwareLicenseProjection>();
			SoftwareProjection projection = CreateProjection(125, licenses);

			Assert.AreEqual(125, projection.BalanceMinor);
			Assert.AreEqual(0, projection.Licenses.Count);
		}

		[Test]
		public void Constructor_NegativeBalance_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				-1,
				Array.Empty<SoftwareLicenseProjection>());

			Assert.AreEqual("balanceMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NullLicenses_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(0, null);

			Assert.AreEqual("licenses", exception.ParamName);
		}

		[Test]
		public void Constructor_ZeroBalanceAndNoLicenses_ProjectsBoundaryValues()
		{
			SoftwareProjection projection = CreateProjection(0, Array.Empty<SoftwareLicenseProjection>());

			Assert.AreEqual(0, projection.BalanceMinor);
			Assert.AreEqual(0, projection.Licenses.Count);
		}
	}
}