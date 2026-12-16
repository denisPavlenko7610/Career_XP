using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CareerXP.Tests
{
	public sealed class ArchitectureTests
	{
		private const string Gameplay = "CareerXP.Gameplay";
		private const string ApplicationLayer = "CareerXP.Application";
		private const string Infrastructure = "CareerXP.Infrastructure";
		private const string Presentation = "CareerXP.Presentation";
		private const string Bootstrap = "CareerXP.Bootstrap";

		private static readonly string[] ForbiddenUsings =
		{
			"UnityEngine",
			"UnityEditor",
			"Unity.",
			"VContainer",
			"RD.",
		};

		[Serializable]
		private sealed class AsmdefData
		{
			public string name;
			public string[] references;
			public bool noEngineReferences;
		}

		private static string RuntimeRoot
		{
			get { return Path.Combine(UnityEngine.Application.dataPath, "_Project", "Runtime"); }
		}

		private static AsmdefData Load(string assemblyName)
		{
			string[] files = Directory.GetFiles(RuntimeRoot, assemblyName + ".asmdef", SearchOption.AllDirectories);
			Assert.AreEqual(1, files.Length, "Expected exactly one asmdef named " + assemblyName);

			AsmdefData data = JsonUtility.FromJson<AsmdefData>(File.ReadAllText(files[0]));
			if (data.references == null)
			{
				data.references = new string[0];
			}

			return data;
		}

		[Test]
		public void Gameplay_References_NoAssembly()
		{
			AsmdefData gameplay = Load(Gameplay);

			CollectionAssert.IsEmpty(gameplay.references, "Gameplay must not reference any assembly");
		}

		[Test]
		public void Application_References_OnlyGameplay()
		{
			AsmdefData application = Load(ApplicationLayer);

			CollectionAssert.AreEquivalent(new[] { Gameplay }, application.references, "Application may reference only Gameplay");
		}

		[TestCase(Gameplay)]
		[TestCase(ApplicationLayer)]
		public void PureLayer_NoEngineReferences_IsEnabled(string assemblyName)
		{
			AsmdefData data = Load(assemblyName);

			Assert.IsTrue(data.noEngineReferences, assemblyName + " must set noEngineReferences");
		}

		[Test]
		public void Infrastructure_References_NeitherPresentationNorBootstrap()
		{
			AsmdefData infrastructure = Load(Infrastructure);

			CollectionAssert.DoesNotContain(infrastructure.references, Presentation);
			CollectionAssert.DoesNotContain(infrastructure.references, Bootstrap);
		}

		[Test]
		public void Presentation_References_NeitherInfrastructureNorBootstrap()
		{
			AsmdefData presentation = Load(Presentation);

			CollectionAssert.DoesNotContain(presentation.references, Infrastructure);
			CollectionAssert.DoesNotContain(presentation.references, Bootstrap);
		}

		[Test]
		public void Bootstrap_References_AllLayers()
		{
			AsmdefData bootstrap = Load(Bootstrap);

			CollectionAssert.IsSupersetOf(bootstrap.references, new[] { Gameplay, ApplicationLayer, Infrastructure, Presentation });
		}

		[Test]
		public void Project_Contains_NoDomainAssembly()
		{
			string[] asmdefs = Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, "_Project"), "*.asmdef", SearchOption.AllDirectories);

			Assert.IsFalse(asmdefs.Any(path => Path.GetFileNameWithoutExtension(path).Contains("Domain")), "A Domain assembly needs an ADR");
		}

		[TestCase("Gameplay")]
		[TestCase("Application")]
		public void PureLayer_Sources_DoNotUseEngineOrSdkNamespaces(string folder)
		{
			string root = Path.Combine(RuntimeRoot, folder);
			List<string> violations = new List<string>();

			foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
			{
				foreach (string line in File.ReadLines(file))
				{
					string trimmed = line.Trim();
					if (!trimmed.StartsWith("using ", StringComparison.Ordinal))
					{
						continue;
					}

					string imported = trimmed.Substring("using ".Length);
					if (imported.StartsWith("static ", StringComparison.Ordinal))
					{
						imported = imported.Substring("static ".Length);
					}

					if (ForbiddenUsings.Any(prefix => imported.StartsWith(prefix, StringComparison.Ordinal)))
					{
						violations.Add(Path.GetFileName(file) + ": " + trimmed);
					}
				}
			}

			CollectionAssert.IsEmpty(violations, folder + " must not import engine, SDK or UI namespaces");
		}
	}
}
