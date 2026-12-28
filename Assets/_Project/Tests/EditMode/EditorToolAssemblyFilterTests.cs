using LifeSim.Editor;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class EditorToolAssemblyFilterTests
	{
		private const string Game = "Library/PlayerScriptAssemblies/LifeSim.Gameplay.dll";
		private const string RenderPipeline = "Library/PlayerScriptAssemblies/Unity.RenderPipelines.Core.Runtime.dll";
		private const string BuildPipeline = "Library/PlayerScriptAssemblies/Unity.ScriptableBuildPipeline.dll";
		private const string Mcp = "Library/PlayerScriptAssemblies/MCPForUnity.Runtime.dll";
		private const string Pipeline = "Library/PlayerScriptAssemblies/Unity.Pipeline.dll";
		private const string Interpreter = "Library/PlayerScriptAssemblies/Unity.Pipeline.IlInterpreter.dll";
		private const string PipelineLibrary = "Plugins/UnityPipeline.System.Reflection.Metadata.dll";

		private static readonly string[] All = { Game, RenderPipeline, BuildPipeline, Mcp, Pipeline, Interpreter, PipelineLibrary };

		[Test]
		public void ReleasePlayerKeepsOnlyGameAndEngineAssemblies()
		{
			string[] kept = EditorToolAssemblyFilter.Filter(All, false);

			CollectionAssert.AreEqual(new[] { Game, RenderPipeline, BuildPipeline }, kept);
		}

		[Test]
		public void DevelopmentPlayerKeepsRuntimePipelineButNotMcp()
		{
			string[] kept = EditorToolAssemblyFilter.Filter(All, true);

			CollectionAssert.AreEqual(new[] { Game, RenderPipeline, BuildPipeline, Pipeline, Interpreter, PipelineLibrary }, kept);
		}
	}
}
