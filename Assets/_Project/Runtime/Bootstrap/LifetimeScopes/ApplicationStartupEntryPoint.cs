using System;
using RD.DependencyInjection;
using RD.Startup;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public sealed class ApplicationStartupEntryPoint : IStartable
	{
		private readonly StartupPipeline _pipeline;

		public ApplicationStartupEntryPoint(StartupPipeline pipeline)
		{
			_pipeline = pipeline;
		}

		public void Start()
		{
			_ = StartPipelineAsync();
		}

		private async Awaitable StartPipelineAsync()
		{
			try
			{
				await _pipeline.StartAsync();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}
	}
}