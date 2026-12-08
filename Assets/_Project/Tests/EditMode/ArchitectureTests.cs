using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class ArchitectureTests
	{
		private const string Gameplay = "LifeSim.Gameplay";
		private const string ApplicationLayer = "LifeSim.Application";
		private const string Infrastructure = "LifeSim.Infrastructure";
		private const string Presentation = "LifeSim.Presentation";
		private const string Bootstrap = "LifeSim.Bootstrap";
		private const string EditorAssembly = "LifeSim.Editor";
		private const string EditModeTests = "LifeSim.EditModeTests";
		private const string PlayModeTests = "LifeSim.PlayModeTests";
		private const string ProjectFolder = "_Project";
		private const string AssemblyPattern = "*.asmdef";
		private const string SourcePattern = "*.cs";
		private const string LifeSimPrefix = "LifeSim.";

		private static readonly string[] ForbiddenInPureLayers =
		{
			"using UnityEngine",
			"using UnityEditor",
			"using VContainer",
			"using Unity."
		};

		private static readonly string[] RetiredAssemblies = { "LifeSim.Domain", "LifeSim.Interaction" };

		[Serializable]
		private sealed class AssemblyDefinition
		{
			public string name;
			public string[] references;
			public bool noEngineReferences;
		}

		private static Dictionary<string, AssemblyDefinition> LoadAssemblies(out Dictionary<string, string> folders)
		{
			string root = Path.Combine(UnityEngine.Application.dataPath, ProjectFolder);
			Dictionary<string, AssemblyDefinition> result = new Dictionary<string, AssemblyDefinition>(StringComparer.Ordinal);
			folders = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (string path in Directory.GetFiles(root, AssemblyPattern, SearchOption.AllDirectories))
			{
				AssemblyDefinition definition = JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
				definition.references = definition.references ?? new string[0];
				result.Add(definition.name, definition);
				folders.Add(definition.name, Path.GetDirectoryName(path));
			}

			return result;
		}

		private static IEnumerable<string> ProjectReferences(AssemblyDefinition definition)
		{
			return definition.references.Where(reference => reference.StartsWith(LifeSimPrefix, StringComparison.Ordinal));
		}

		[Test]
		public void TargetLayersExistAndRetiredAssembliesAreGone()
		{
			Dictionary<string, AssemblyDefinition> assemblies = LoadAssemblies(out Dictionary<string, string> _);

			foreach (string layer in new[] { Gameplay, ApplicationLayer, Infrastructure, Presentation, Bootstrap, EditorAssembly, EditModeTests, PlayModeTests })
			{
				Assert.That(assemblies.ContainsKey(layer), Is.True, layer);
			}

			foreach (string retired in RetiredAssemblies)
			{
				Assert.That(assemblies.ContainsKey(retired), Is.False, retired);
			}
		}

		[Test]
		public void GameplayAndApplicationHaveNoEngineAndNoUpwardDependencies()
		{
			Dictionary<string, AssemblyDefinition> assemblies = LoadAssemblies(out Dictionary<string, string> _);

			Assert.That(assemblies[Gameplay].noEngineReferences, Is.True);
			Assert.That(assemblies[Gameplay].references, Is.Empty);
			Assert.That(assemblies[ApplicationLayer].noEngineReferences, Is.True);
			Assert.That(assemblies[ApplicationLayer].references, Is.EquivalentTo(new[] { Gameplay }));
		}

		[Test]
		public void LayerDirectionsAreRespected()
		{
			Dictionary<string, AssemblyDefinition> assemblies = LoadAssemblies(out Dictionary<string, string> _);
			string[] runtimeUpperLayers = { Infrastructure, Presentation, Bootstrap };

			foreach (string layer in runtimeUpperLayers)
			{
				Assert.That(ProjectReferences(assemblies[layer]), Has.None.EqualTo(EditorAssembly), layer);
				Assert.That(ProjectReferences(assemblies[layer]), Has.None.EqualTo(EditModeTests), layer);
				Assert.That(ProjectReferences(assemblies[layer]), Has.None.EqualTo(PlayModeTests), layer);
			}

			Assert.That(ProjectReferences(assemblies[Infrastructure]), Has.None.EqualTo(Presentation));
			Assert.That(ProjectReferences(assemblies[Infrastructure]), Has.None.EqualTo(Bootstrap));
			Assert.That(ProjectReferences(assemblies[Presentation]), Has.None.EqualTo(Infrastructure));
			Assert.That(ProjectReferences(assemblies[Presentation]), Has.None.EqualTo(Bootstrap));

			foreach (AssemblyDefinition other in assemblies.Values.Where(definition => definition.name != EditorAssembly && definition.name != PlayModeTests))
			{
				Assert.That(ProjectReferences(other), Has.None.EqualTo(Bootstrap), other.name);
			}
		}

		[Test]
		public void ProjectAssembliesFormAnAcyclicGraph()
		{
			Dictionary<string, AssemblyDefinition> assemblies = LoadAssemblies(out Dictionary<string, string> _);
			HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> active = new HashSet<string>(StringComparer.Ordinal);

			foreach (string name in assemblies.Keys)
			{
				AssertNoCycle(name, assemblies, done, active);
			}
		}

		[Test]
		public void PureLayerSourcesDoNotUseEngineOrContainerApis()
		{
			LoadAssemblies(out Dictionary<string, string> folders);

			foreach (string layer in new[] { Gameplay, ApplicationLayer })
			{
				foreach (string path in Directory.GetFiles(folders[layer], SourcePattern, SearchOption.AllDirectories))
				{
					string text = File.ReadAllText(path);

					foreach (string forbidden in ForbiddenInPureLayers)
					{
						Assert.That(text.Contains(forbidden), Is.False, path + " uses '" + forbidden + "'");
					}
				}
			}
		}

		[Test]
		public void NoSourceUsesRetiredNamespaces()
		{
			LoadAssemblies(out Dictionary<string, string> folders);

			foreach (KeyValuePair<string, string> folder in folders)
			{
				foreach (string path in Directory.GetFiles(folder.Value, SourcePattern, SearchOption.AllDirectories))
				{
					if (path.EndsWith("ArchitectureTests.cs", StringComparison.Ordinal))
					{
						continue;
					}

					string text = File.ReadAllText(path);

					foreach (string retired in RetiredAssemblies)
					{
						Assert.That(text.Contains("namespace " + retired), Is.False, path);
						Assert.That(text.Contains("using " + retired), Is.False, path);
					}
				}
			}
		}

		private static void AssertNoCycle(string name, Dictionary<string, AssemblyDefinition> assemblies, HashSet<string> done, HashSet<string> active)
		{
			if (done.Contains(name))
			{
				return;
			}

			Assert.That(active.Add(name), Is.True, "Assembly cycle through " + name);

			foreach (string reference in ProjectReferences(assemblies[name]))
			{
				if (assemblies.ContainsKey(reference))
				{
					AssertNoCycle(reference, assemblies, done, active);
				}
			}

			active.Remove(name);
			done.Add(name);
		}
	}
}
