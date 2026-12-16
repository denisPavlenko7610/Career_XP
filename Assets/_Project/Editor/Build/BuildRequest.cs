using System;
using System.Collections.Generic;
using UnityEditor;

namespace CareerXP.Editor.Build
{
	public sealed class BuildRequest
	{
		public const string TargetArgument = "-buildTarget";
		public const string OutputArgument = "-buildOutput";
		public const string DevelopmentArgument = "-developmentBuild";

		public BuildRequest(BuildTarget target, string outputPath, bool development)
		{
			Target = target;
			OutputPath = outputPath;
			Development = development;
		}

		public BuildTarget Target { get; }

		public string OutputPath { get; }

		public bool Development { get; }

		public static bool TryParse(IReadOnlyList<string> args, out BuildRequest request, out string error)
		{
			request = null;
			error = null;

			string targetValue = ReadValue(args, TargetArgument);
			string outputPath = ReadValue(args, OutputArgument);
			bool development = Contains(args, DevelopmentArgument);

			if (string.IsNullOrWhiteSpace(targetValue))
			{
				error = "Missing " + TargetArgument + " argument.";

				return false;
			}

			if (!Enum.TryParse(targetValue, true, out BuildTarget target) || !Enum.IsDefined(typeof(BuildTarget), target))
			{
				error = "Unknown build target '" + targetValue + "'.";

				return false;
			}

			if (string.IsNullOrWhiteSpace(outputPath))
			{
				error = "Missing " + OutputArgument + " argument.";

				return false;
			}

			request = new BuildRequest(target, outputPath, development);

			return true;
		}

		private static string ReadValue(IReadOnlyList<string> args, string name)
		{
			for (int i = 0; i < args.Count - 1; i++)
			{
				if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
				{
					return args[i + 1];
				}
			}

			return null;
		}

		private static bool Contains(IReadOnlyList<string> args, string name)
		{
			for (int i = 0; i < args.Count; i++)
			{
				if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}
	}
}
