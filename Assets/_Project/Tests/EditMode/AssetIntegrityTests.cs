using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class AssetIntegrityTests
	{
		private const string ProjectFolder = "Assets/_Project";
		private const string YamlHeader = "%YAML";
		private const string BakedNavMeshSuffix = "_NavMesh.asset";
		private const string BuiltInGuidPrefix = "0000000000000000";
		private const int MinimumScenes = 3;
		private const int MinimumPrefabs = 6;
		private const int MinimumAssets = 30;

		private static readonly string[] YamlExtensions = { ".unity", ".prefab", ".asset", ".mat", ".controller", ".overrideController", ".anim", ".playable", ".mask" };
		private static readonly string[] UiExtensions = { ".uxml", ".uss", ".tss" };
		private static readonly Regex ScriptReference = new Regex(@"m_Script: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: 3)?\}", RegexOptions.Compiled);
		private static readonly Regex ExternalReference = new Regex(@"fileID: -?\d+, guid: ([0-9a-f]{32}), type: \d+", RegexOptions.Compiled);
		private static readonly Regex LocalReference = new Regex(@"\{fileID: (-?\d+)\}", RegexOptions.Compiled);
		private static readonly Regex Anchor = new Regex(@"^--- !u!\d+ &(-?\d+)", RegexOptions.Compiled | RegexOptions.Multiline);
		private static readonly Regex UiReference = new Regex(@"guid=([0-9a-f]{32})", RegexOptions.Compiled);

		private static List<string> YamlFiles()
		{
			return Files(YamlExtensions).FindAll(IsTextSerialized);
		}

		private static bool IsTextSerialized(string path)
		{
			return File.ReadAllText(path).StartsWith(YamlHeader, System.StringComparison.Ordinal);
		}

		private static List<string> Files(string[] extensions)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", ProjectFolder));
			List<string> files = new List<string>();

			foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
			{
				if (System.Array.IndexOf(extensions, Path.GetExtension(path)) >= 0)
				{
					files.Add(path);
				}
			}

			return files;
		}

		private static string Relative(string fullPath)
		{
			string normalized = fullPath.Replace('\\', '/');

			return normalized.Substring(normalized.IndexOf(ProjectFolder, System.StringComparison.Ordinal));
		}

		private static void AssertNoProblems(List<string> problems)
		{
			Assert.That(problems, Is.Empty, "\n" + string.Join("\n", problems));
		}

		[Test]
		public void EveryProjectAssetThatCarriesReferencesIsTextSerializedAndScanned()
		{
			List<string> problems = new List<string>();
			int scenes = 0;
			int prefabs = 0;
			int assets = 0;

			foreach (string path in Files(YamlExtensions))
			{
				if (!IsTextSerialized(path) && !path.EndsWith(BakedNavMeshSuffix, System.StringComparison.Ordinal))
				{
					problems.Add(Relative(path) + ": not text serialized, so references cannot be verified");
				}

				string extension = Path.GetExtension(path);
				scenes += extension == ".unity" ? 1 : 0;
				prefabs += extension == ".prefab" ? 1 : 0;
				assets += extension == ".asset" ? 1 : 0;
			}

			AssertNoProblems(problems);
			Assert.That(scenes, Is.GreaterThanOrEqualTo(MinimumScenes), "The scan found too few scenes; the folder layout changed.");
			Assert.That(prefabs, Is.GreaterThanOrEqualTo(MinimumPrefabs), "The scan found too few prefabs; the folder layout changed.");
			Assert.That(assets, Is.GreaterThanOrEqualTo(MinimumAssets), "The scan found too few assets; the folder layout changed.");
		}

		[Test]
		public void NoComponentOrAssetReferencesAMissingOrUnloadableScript()
		{
			List<string> problems = new List<string>();
			Dictionary<string, string> verdicts = new Dictionary<string, string>();

			foreach (string path in YamlFiles())
			{
				foreach (string problem in ScriptProblems(File.ReadAllText(path), guid => CachedVerdict(verdicts, guid)))
				{
					problems.Add(Relative(path) + ": " + problem);
				}
			}

			AssertNoProblems(problems);
		}

		[Test]
		public void NoSerializedReferenceOrUiDocumentPointsAtAnAssetThatNoLongerExists()
		{
			List<string> problems = new List<string>();
			Dictionary<string, bool> exists = new Dictionary<string, bool>();

			foreach (string path in YamlFiles())
			{
				foreach (string problem in MissingAssets(File.ReadAllText(path), ExternalReference, guid => CachedExists(exists, guid)))
				{
					problems.Add(Relative(path) + ": " + problem);
				}
			}

			foreach (string path in Files(UiExtensions))
			{
				foreach (string problem in MissingAssets(File.ReadAllText(path), UiReference, guid => CachedExists(exists, guid)))
				{
					problems.Add(Relative(path) + ": " + problem);
				}
			}

			AssertNoProblems(problems);
		}

		[Test]
		public void EveryLocalReferenceInsideAFilePointsAtAnObjectOfThatFile()
		{
			List<string> problems = new List<string>();

			foreach (string path in YamlFiles())
			{
				foreach (string problem in DanglingLocalReferences(File.ReadAllText(path)))
				{
					problems.Add(Relative(path) + ": " + problem);
				}
			}

			AssertNoProblems(problems);
		}

		[Test]
		public void TheScannersCatchBrokenScriptsAssetsAndLocalReferences()
		{
			const string Healthy = "--- !u!1 &10\nGameObject:\n  m_Component:\n  - component: {fileID: 20}\n--- !u!114 &20\nMonoBehaviour:\n  m_GameObject: {fileID: 10}\n  m_Script: {fileID: 11500000, guid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa, type: 3}\n  m_Skybox: {fileID: 2100000, guid: 0000000000000000f000000000000000, type: 0}\n  m_Icon: {fileID: 0}\n";
			const string NoScript = "--- !u!114 &20\nMonoBehaviour:\n  m_Script: {fileID: 0}\n";
			const string DeadScript = "--- !u!114 &20\nMonoBehaviour:\n  m_Script: {fileID: 11500000, guid: bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb, type: 3}\n";
			const string DeadAsset = "--- !u!114 &20\nMonoBehaviour:\n  m_Material: {fileID: 2100000, guid: cccccccccccccccccccccccccccccccc, type: 2}\n";
			const string DeadUiReference = "<ui:Style src=\"project://database/Assets/x.uss?fileID=7433441132597879392&amp;guid=dddddddddddddddddddddddddddddddd&amp;type=3#x\"/>";
			const string Dangling = "--- !u!1 &10\nGameObject:\n  m_Component:\n  - component: {fileID: 99}\n";

			Assert.That(ScriptProblems(Healthy, guid => null), Is.Empty);
			Assert.That(MissingAssets(Healthy, ExternalReference, guid => true), Is.Empty);
			Assert.That(MissingAssets(Healthy, ExternalReference, guid => false).Count, Is.EqualTo(1), "Only the built-in skybox is exempt, the script guid is not.");
			Assert.That(DanglingLocalReferences(Healthy), Is.Empty);

			Assert.That(ScriptProblems(NoScript, guid => null).Count, Is.EqualTo(1));
			Assert.That(ScriptProblems(DeadScript, guid => "gone").Count, Is.EqualTo(1));
			Assert.That(MissingAssets(DeadAsset, ExternalReference, guid => false).Count, Is.EqualTo(1));
			Assert.That(MissingAssets(DeadAsset, ExternalReference, guid => true), Is.Empty);
			Assert.That(MissingAssets(DeadUiReference, UiReference, guid => false).Count, Is.EqualTo(1));
			Assert.That(DanglingLocalReferences(Dangling).Count, Is.EqualTo(1));
		}

		private static List<string> ScriptProblems(string text, System.Func<string, string> verdictOf)
		{
			List<string> problems = new List<string>();

			foreach (Match match in ScriptReference.Matches(text))
			{
				if (!match.Groups[2].Success)
				{
					problems.Add("component without a script (m_Script fileID " + match.Groups[1].Value + ")");

					continue;
				}

				string verdict = verdictOf(match.Groups[2].Value);

				if (verdict != null)
				{
					problems.Add(verdict);
				}
			}

			return problems;
		}

		private static List<string> MissingAssets(string text, Regex pattern, System.Func<string, bool> exists)
		{
			List<string> problems = new List<string>();
			HashSet<string> reported = new HashSet<string>();

			foreach (Match match in pattern.Matches(text))
			{
				string guid = match.Groups[1].Value;

				if (guid.StartsWith(BuiltInGuidPrefix, System.StringComparison.Ordinal))
				{
					continue;
				}

				if (!exists(guid) && reported.Add(guid))
				{
					problems.Add("reference to missing asset " + guid);
				}
			}

			return problems;
		}

		private static List<string> DanglingLocalReferences(string text)
		{
			List<string> problems = new List<string>();
			HashSet<string> anchors = new HashSet<string>();

			foreach (Match anchor in Anchor.Matches(text))
			{
				anchors.Add(anchor.Groups[1].Value);
			}

			HashSet<string> reported = new HashSet<string>();

			foreach (Match reference in LocalReference.Matches(text))
			{
				string fileId = reference.Groups[1].Value;

				if (fileId != "0" && !anchors.Contains(fileId) && reported.Add(fileId))
				{
					problems.Add("reference to object " + fileId + " which is not in the file");
				}
			}

			return problems;
		}

		private static string CachedVerdict(Dictionary<string, string> verdicts, string guid)
		{
			if (!verdicts.TryGetValue(guid, out string verdict))
			{
				verdict = CheckScript(guid);
				verdicts.Add(guid, verdict);
			}

			return verdict;
		}

		private static bool CachedExists(Dictionary<string, bool> exists, string guid)
		{
			if (!exists.TryGetValue(guid, out bool found))
			{
				found = !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
				exists.Add(guid, found);
			}

			return found;
		}

		private static string CheckScript(string guid)
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(guid);

			if (string.IsNullOrEmpty(assetPath))
			{
				return "script " + guid + " does not exist";
			}

			MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(assetPath);

			if (script == null)
			{
				return assetPath + " is not a script";
			}

			if (script.GetClass() == null)
			{
				return assetPath + " has no loadable class (renamed, moved to a failed assembly or not a MonoBehaviour)";
			}

			return null;
		}
	}
}
