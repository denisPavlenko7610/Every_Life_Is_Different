using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LifeSim.Editor.Content;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Task018AssetBindingUpdater
{
	private const string VerifiedStatus = "VERIFIED";
	private const string UnverifiedStatus = "UNVERIFIED";
	private const string DisabledRuntimeGate = "disabled_until_asset_validation";
	private const string Grab3DFoodLicensePath = "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Food/License.txt";
	private const string HouseLicensePath = "Assets/ThirdPartyAssets/Packs/Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/License.txt";
	private const string SushiLicensePath = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/License.txt";
	private const string UltimateFoodLicensePath = "Assets/ThirdPartyAssets/Packs/Ultimate Food Pack - Oct 2019-20261207T115330Z-1-001/Ultimate Food Pack - Oct 2019/License.txt";
	private const string KenneyFoodLicensePath = "Assets/ThirdPartyAssets/Packs/Kenney Food Kit/License.txt";

	private readonly struct BindingUpdate
	{
		public readonly string Catalog;
		public readonly string Id;
		public readonly string AssetPath;
		public readonly string Guid;
		public readonly string SourceCandidate;
		public readonly string LicensePath;
		public readonly string LicenseRecord;
		public readonly string AuditNotes;

		public BindingUpdate(string catalog, string id, string assetPath, string guid, string sourceCandidate, string licensePath, string licenseRecord, string auditNotes)
		{
			Catalog = catalog;
			Id = id;
			AssetPath = assetPath;
			Guid = guid;
			SourceCandidate = sourceCandidate;
			LicensePath = licensePath;
			LicenseRecord = licenseRecord;
			AuditNotes = auditNotes;
		}
	}

	private readonly struct ExceptionUpdate
	{
		public readonly string Catalog;
		public readonly string Id;
		public readonly string SourceCandidate;
		public readonly string AuditNotes;

		public ExceptionUpdate(string catalog, string id, string sourceCandidate, string auditNotes)
		{
			Catalog = catalog;
			Id = id;
			SourceCandidate = sourceCandidate;
			AuditNotes = auditNotes;
		}
	}

	public static string Apply()
	{
		string projectRoot = Directory.GetParent(Application.dataPath).FullName;
		string bindingsPath = Path.Combine(projectRoot, "Docs", "Docs", "GameData", "AssetBindings.csv");
		string clothingPath = Path.Combine(projectRoot, "Docs", "Docs", "GameData", "Clothing.csv");
		string registerPath = Path.Combine(projectRoot, "Docs", "Docs", "ASSET_REGISTER.csv");
		bool bindingsHasBom;
		bool clothingHasBom;
		bool registerHasBom;
		string bindingsOriginal = ReadUtf8(bindingsPath, out bindingsHasBom);
		string clothingOriginal = ReadUtf8(clothingPath, out clothingHasBom);
		string registerOriginal = ReadUtf8(registerPath, out registerHasBom);
		BindingUpdate[] updates = BuildVerifiedBindings();
		ExceptionUpdate[] exceptions = FoodExceptions();

		foreach (BindingUpdate update in updates)
		{
			string actualGuid = AssetDatabase.AssetPathToGUID(update.AssetPath);
			string licenseAbsolutePath = Path.Combine(projectRoot, update.LicensePath.Replace('/', Path.DirectorySeparatorChar));

			if (actualGuid != update.Guid)
			{
				throw new InvalidOperationException("Prefab GUID changed or is missing: " + update.AssetPath);
			}

			if (!File.Exists(licenseAbsolutePath))
			{
				throw new InvalidOperationException("License file is missing: " + update.LicensePath);
			}

			if (update.Catalog == "Food.csv" && update.Id == "sandwich" && !File.Exists(Path.Combine(projectRoot, KenneyFoodLicensePath.Replace('/', Path.DirectorySeparatorChar))))
			{
				throw new InvalidOperationException("Kenney Food Kit license file is missing: " + KenneyFoodLicensePath);
			}

			if (update.Catalog == "Food.csv" && update.Id == "rice_chicken" && !File.Exists(Path.Combine(projectRoot, UltimateFoodLicensePath.Replace('/', Path.DirectorySeparatorChar))))
			{
				throw new InvalidOperationException("Composite food model license file is missing: " + UltimateFoodLicensePath);
			}
		}

		string bindingsUpdated = UpdateBindings(bindingsOriginal, updates, exceptions, out int changedBindings);
		string clothingUpdated = UpdateClothingCatalog(clothingOriginal, LifeSim.Editor.Clothing.ClothingPrefabBuilder.VerifiedIds(), out int changedClothingRows);
		string registerUpdated = UpdateRegister(registerOriginal, FoodRegisterFields(), FoodRegisterPreviousFields(), out bool foodRegisterChanged);
		registerUpdated = UpdateRegister(registerUpdated, PropsRegisterFields(), out bool propsRegisterChanged);
		registerUpdated = UpdateRegister(registerUpdated, KenneyFoodRegisterFields(), out bool kenneyFoodRegisterChanged);

		if (ReadUtf8(bindingsPath, out bool currentBindingsHasBom) != bindingsOriginal || currentBindingsHasBom != bindingsHasBom)
		{
			throw new InvalidOperationException("AssetBindings.csv changed while the update was being prepared.");
		}

		if (ReadUtf8(clothingPath, out bool currentClothingHasBom) != clothingOriginal || currentClothingHasBom != clothingHasBom)
		{
			throw new InvalidOperationException("Clothing.csv changed while the update was being prepared.");
		}

		if (ReadUtf8(registerPath, out bool currentRegisterHasBom) != registerOriginal || currentRegisterHasBom != registerHasBom)
		{
			throw new InvalidOperationException("ASSET_REGISTER.csv changed while the update was being prepared.");
		}

		if (!string.Equals(bindingsOriginal, bindingsUpdated, StringComparison.Ordinal))
		{
			File.WriteAllText(bindingsPath, bindingsUpdated, new UTF8Encoding(bindingsHasBom));
		}

		if (!string.Equals(clothingOriginal, clothingUpdated, StringComparison.Ordinal))
		{
			File.WriteAllText(clothingPath, clothingUpdated, new UTF8Encoding(clothingHasBom));
		}

		if (!string.Equals(registerOriginal, registerUpdated, StringComparison.Ordinal))
		{
			File.WriteAllText(registerPath, registerUpdated, new UTF8Encoding(registerHasBom));
		}

		return "Task 018 bindings updated; changed rows: " + changedBindings + "; Clothing.csv rows updated: " + changedClothingRows + "; food register row " + (foodRegisterChanged ? "added" : "already current") + "; props register row " + (propsRegisterChanged ? "added" : "already current") + "; Kenney Food register row " + (kenneyFoodRegisterChanged ? "added" : "already current") + ".";
	}

	public static string InspectClothingMeshes()
	{
		string menRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Separate Skeletal Meshes and Animations/";
		string womenRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/Separate Skeletal Meshes and Animations/";
		string[] paths =
		{
			menRoot + "Casual_2/Casual2_Body.fbx",
			menRoot + "Casual_2/Casual2_Legs.fbx",
			menRoot + "Casual_2/Casual2_Feet.fbx",
			menRoot + "Casual_Hoodie/Casual_Body.fbx",
			menRoot + "Casual_Hoodie/Casual_Legs.fbx",
			menRoot + "Casual_Hoodie/Casual_Feet.fbx",
			menRoot + "Farmer/Farmer_Body.fbx",
			menRoot + "Farmer/Farmer_Legs.fbx",
			menRoot + "Farmer/Farmer_Feet.fbx",
			menRoot + "Punk/Punk_Body.fbx",
			menRoot + "Punk/Punk_Legs.fbx",
			menRoot + "Punk/Punk_Feet.fbx",
			menRoot + "Suit/Suit_Body.fbx",
			menRoot + "Suit/Suit_Legs.fbx",
			menRoot + "Suit/Suit_Feet.fbx",
			menRoot + "Worker/Worker_Body.fbx",
			menRoot + "Worker/Worker_Legs.fbx",
			menRoot + "Worker/Worker_Feet.fbx",
			womenRoot + "Casual/Casual_Body.fbx",
			womenRoot + "Casual/Casual_Legs.fbx",
			womenRoot + "Casual/Casual_Feet.fbx",
			womenRoot + "Formal/Formal_Body.fbx",
			womenRoot + "Formal/Formal_Legs.fbx",
			womenRoot + "Suit/Suit_Body.fbx",
			womenRoot + "Suit/Suit_Legs.fbx",
			womenRoot + "Worker/Worker_Body.fbx",
			womenRoot + "Worker/Worker_Legs.fbx",
			womenRoot + "Worker/Worker_Feet.fbx",
			womenRoot + "Punk/Punk_Body.fbx",
			womenRoot + "Punk/Punk_Legs.fbx",
			womenRoot + "Punk/Punk_Feet.fbx"
		};
		StringBuilder result = new StringBuilder();
		string referenceBoneSignature = null;

		foreach (string path in paths)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);

			if (asset == null)
			{
				result.Append(path + "|missing\n");

				continue;
			}

			SkinnedMeshRenderer[] renderers = asset.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			result.Append(path + "|renderers=" + renderers.Length);

			foreach (SkinnedMeshRenderer renderer in renderers)
			{
				string boneSignature = BoneSignature(renderer.bones);
				bool sameBoneOrder = referenceBoneSignature == null || string.Equals(referenceBoneSignature, boneSignature, StringComparison.Ordinal);

				if (referenceBoneSignature == null)
				{
					referenceBoneSignature = boneSignature;
				}

				string bones = string.Empty;

				for (int index = 0; index < Math.Min(6, renderer.bones.Length); index++)
				{
					bones += (index == 0 ? string.Empty : ",") + renderer.bones[index].name;
				}

				string materials = string.Empty;

				for (int index = 0; index < renderer.sharedMaterials.Length; index++)
				{
					Material material = renderer.sharedMaterials[index];
					materials += (index == 0 ? string.Empty : ",") + (material == null ? "null" : material.name + ":baseColor=" + material.HasProperty("_BaseColor") + ":color=" + material.HasProperty("_Color"));
				}

				string mesh = renderer.sharedMesh == null ? "null" : renderer.sharedMesh.name + ":bindposes=" + renderer.sharedMesh.bindposes.Length;
				result.Append("|renderer=" + renderer.name + ":mesh=" + mesh + ":bones=" + renderer.bones.Length + ":sameBoneOrder=" + sameBoneOrder + ":root=" + (renderer.rootBone == null ? "null" : renderer.rootBone.name) + ":materials=" + materials + ":firstBones=" + bones);
			}

			result.Append("\n");
		}

		return result.ToString();
	}

	public static string BuildFoodPrefabs()
	{
		LifeSim.Editor.Food.FoodPrefabBuilder.Build();
		string sandwichPrefabPath = "Assets/_Project/Prefabs/Food/sandwich.prefab";

		return sandwichPrefabPath + "|" + AssetDatabase.AssetPathToGUID(sandwichPrefabPath);
	}

	public static string BuildClothingPrefabs()
	{
		LifeSim.Editor.Clothing.ClothingPrefabBuilder.Build();
		StringBuilder result = new StringBuilder();

		foreach (string id in LifeSim.Editor.Clothing.ClothingPrefabBuilder.VerifiedIds())
		{
			string path = LifeSim.Editor.Clothing.ClothingPrefabBuilder.PrefabPath(id);
			result.Append(id + "=" + AssetDatabase.AssetPathToGUID(path) + "\n");
		}

		return result.ToString();
	}

	public static string InspectSandwichPrefab()
	{
		const string prefabPath = "Assets/_Project/Prefabs/Food/sandwich.prefab";
		GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

		if (prefab == null)
		{
			throw new InvalidOperationException("Sandwich prefab not found: " + prefabPath);
		}

		StringBuilder result = new StringBuilder();
		Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);

		foreach (Renderer renderer in renderers)
		{
			Mesh mesh = null;

			if (renderer is SkinnedMeshRenderer skinnedRenderer)
			{
				mesh = skinnedRenderer.sharedMesh;
			}
			else
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				mesh = filter == null ? null : filter.sharedMesh;
			}

			result.Append(renderer.name + "|mesh=" + (mesh == null ? "null" : mesh.name + ":" + AssetDatabase.GetAssetPath(mesh)));

			foreach (Material material in renderer.sharedMaterials)
			{
				Texture texture = null;

				if (material != null && material.HasProperty("_BaseMap"))
				{
					texture = material.GetTexture("_BaseMap");
				}
				else if (material != null && material.HasProperty("_MainTex"))
				{
					texture = material.GetTexture("_MainTex");
				}

				result.Append("|material=" + (material == null ? "null" : material.name + ":" + AssetDatabase.GetAssetPath(material) + ":texture=" + (texture == null ? "null" : AssetDatabase.GetAssetPath(texture))));
			}

			result.Append("\n");
		}

		return result.ToString();
	}

	public static string CreateClothingPreviewScene()
	{
		Scene existingScene = FindClothingPreviewScene();

		if (existingScene.IsValid() && existingScene.isLoaded)
		{
			throw new InvalidOperationException("Clothing preview scene is already open; refusing to replace it.");
		}

		string menRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Separate Skeletal Meshes and Animations/";
		string womenRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/Separate Skeletal Meshes and Animations/";
		string[][] outfits =
		{
			new[] { "Men Casual 2", menRoot + "Casual_2/Casual2_Body.fbx", menRoot + "Casual_2/Casual2_Legs.fbx", menRoot + "Casual_2/Casual2_Feet.fbx" },
			new[] { "Men Hoodie", menRoot + "Casual_Hoodie/Casual_Body.fbx", menRoot + "Casual_Hoodie/Casual_Legs.fbx", menRoot + "Casual_Hoodie/Casual_Feet.fbx" },
			new[] { "Men Farmer", menRoot + "Farmer/Farmer_Body.fbx", menRoot + "Farmer/Farmer_Legs.fbx", menRoot + "Farmer/Farmer_Feet.fbx" },
			new[] { "Men Punk", menRoot + "Punk/Punk_Body.fbx", menRoot + "Punk/Punk_Legs.fbx", menRoot + "Punk/Punk_Feet.fbx" },
			new[] { "Men Suit", menRoot + "Suit/Suit_Body.fbx", menRoot + "Suit/Suit_Legs.fbx", menRoot + "Suit/Suit_Feet.fbx" },
			new[] { "Men Worker", menRoot + "Worker/Worker_Body.fbx", menRoot + "Worker/Worker_Legs.fbx", menRoot + "Worker/Worker_Feet.fbx" },
			new[] { "Women Casual", womenRoot + "Casual/Casual_Body.fbx", womenRoot + "Casual/Casual_Legs.fbx", womenRoot + "Casual/Casual_Feet.fbx" },
			new[] { "Women Formal", womenRoot + "Formal/Formal_Body.fbx", womenRoot + "Formal/Formal_Legs.fbx", womenRoot + "Formal/Formal_Feet.fbx" },
			new[] { "Women Punk", womenRoot + "Punk/Punk_Body.fbx", womenRoot + "Punk/Punk_Legs.fbx", womenRoot + "Punk/Punk_Feet.fbx" },
			new[] { "Women Suit", womenRoot + "Suit/Suit_Body.fbx", womenRoot + "Suit/Suit_Legs.fbx", womenRoot + "Suit/Suit_Feet.fbx" },
			new[] { "Women Worker", womenRoot + "Worker/Worker_Body.fbx", womenRoot + "Worker/Worker_Legs.fbx", womenRoot + "Worker/Worker_Feet.fbx" }
		};
		Scene previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
		EditorSceneManager.SetActiveScene(previewScene);
		GameObject marker = new GameObject("__GeneratedByVisualPrototypeBuilder");
		SceneManager.MoveGameObjectToScene(marker, previewScene);
		GameObject previewMarker = new GameObject("Task018ClothingPreview");
		previewMarker.transform.SetParent(marker.transform, false);
		GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
		floor.name = "PreviewFloor";
		floor.transform.position = new Vector3(0f, -0.02f, 0f);
		floor.transform.localScale = new Vector3(2f, 1f, 1f);
		GameObject lightObject = new GameObject("PreviewLight");
		Light light = lightObject.AddComponent<Light>();
		light.type = LightType.Directional;
		light.intensity = 1.2f;
		lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
		GameObject cameraObject = new GameObject("PreviewCamera");
		Camera camera = cameraObject.AddComponent<Camera>();
		camera.orthographic = true;
		camera.orthographicSize = 9f;
		camera.backgroundColor = new Color(0.82f, 0.86f, 0.89f);
		camera.clearFlags = CameraClearFlags.SolidColor;
		cameraObject.transform.position = new Vector3(0f, 6f, -19f);
		cameraObject.transform.LookAt(new Vector3(0f, 1f, 0f));
		int columns = 6;

		for (int index = 0; index < outfits.Length; index++)
		{
			int row = index / columns;
			int column = index % columns;
			GameObject outfitRoot = new GameObject(outfits[index][0]);
			SceneManager.MoveGameObjectToScene(outfitRoot, previewScene);
			Vector3 position = new Vector3((column - 2.5f) * 2.4f, 0f, row * 4f);

			for (int partIndex = 1; partIndex < outfits[index].Length; partIndex++)
			{
				GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(outfits[index][partIndex]);

				if (asset == null)
				{
					EditorSceneManager.CloseScene(previewScene, true);
					throw new InvalidOperationException("Clothing preview mesh is missing: " + outfits[index][partIndex]);
				}

				GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, previewScene);
				instance.transform.SetParent(outfitRoot.transform, false);
			}

			Bounds bounds = CalculateBounds(outfitRoot);
			outfitRoot.transform.localScale = Vector3.one * (1.7f / bounds.size.y);
			outfitRoot.transform.position = position + new Vector3(0f, -bounds.min.y * outfitRoot.transform.localScale.y, 0f);
		}

		return "Task018ClothingPreview|outfits=" + outfits.Length;
	}

	public static string CloseClothingPreviewScene()
	{
		Scene previewScene = FindClothingPreviewScene();

		if (previewScene.IsValid() && previewScene.isLoaded)
		{
			EditorSceneManager.CloseScene(previewScene, true);
		}

		Scene mainMenu = SceneManager.GetSceneByPath("Assets/_Project/Scenes/MainMenu.unity");

		if (mainMenu.IsValid() && mainMenu.isLoaded)
		{
			EditorSceneManager.SetActiveScene(mainMenu);
		}

		return "Preview closed; MainMenu active=" + (mainMenu.IsValid() && mainMenu.isLoaded);
	}

	private static Scene FindClothingPreviewScene()
	{
		for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
		{
			Scene scene = SceneManager.GetSceneAt(sceneIndex);

			if (!scene.isLoaded)
			{
				continue;
			}

			foreach (GameObject root in scene.GetRootGameObjects())
			{
				if (root.name == "__GeneratedByVisualPrototypeBuilder" && root.transform.Find("Task018ClothingPreview") != null)
				{
					return scene;
				}
			}
		}

		return default;
	}

	private static Bounds CalculateBounds(GameObject target)
	{
		Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

		if (renderers.Length == 0)
		{
			throw new InvalidOperationException("No renderers under " + target.name);
		}

		Bounds bounds = renderers[0].bounds;

		for (int index = 1; index < renderers.Length; index++)
		{
			bounds.Encapsulate(renderers[index].bounds);
		}

		return bounds;
	}

	private static string BoneSignature(Transform[] bones)
	{
		StringBuilder result = new StringBuilder();

		foreach (Transform bone in bones)
		{
			if (result.Length > 0)
			{
				result.Append('|');
			}

			result.Append(bone == null ? "null" : bone.name);
		}

		return result.ToString();
	}

	private static string UpdateBindings(string original, BindingUpdate[] updates, ExceptionUpdate[] foodExceptions, out int changedRows)
	{
		CsvTable table = CsvTable.Parse("AssetBindings", original);

		if (table.Issues.Count > 0)
		{
			throw new InvalidOperationException("AssetBindings.csv has parse issues: " + table.Issues[0].Message);
		}

		Dictionary<string, int> columns = ColumnMap(table.Header);
		Dictionary<string, BindingUpdate> updateMap = new Dictionary<string, BindingUpdate>();
		Dictionary<string, ExceptionUpdate> exceptionMap = new Dictionary<string, ExceptionUpdate>();

		foreach (BindingUpdate update in updates)
		{
			updateMap.Add(Key(update.Catalog, update.Id), update);
		}

		foreach (ExceptionUpdate exception in foodExceptions)
		{
			exceptionMap.Add(Key(exception.Catalog, exception.Id), exception);
		}

		string[] lines = original.Split('\n');
		HashSet<string> updatedBindings = new HashSet<string>();
		HashSet<string> updatedExceptions = new HashSet<string>();
		int clothingExceptionCount = 0;
		changedRows = 0;

		foreach (CsvRow row in table.Rows)
		{
			if (row.Get("edition") != "demo")
			{
				continue;
			}

			string catalog = row.Get("definition_catalog");
			string id = row.Get("logical_id");
			string key = Key(catalog, id);

			if (updateMap.TryGetValue(key, out BindingUpdate update))
			{
				if (!updatedBindings.Add(key))
				{
					throw new InvalidOperationException("Duplicate demo binding: " + key);
				}

				if (ApplyVerifiedUpdate(lines, row, columns, update))
				{
					changedRows++;
				}

				continue;
			}

			if (exceptionMap.TryGetValue(key, out ExceptionUpdate exception))
			{
				if (!updatedExceptions.Add(key))
				{
					throw new InvalidOperationException("Duplicate demo exception: " + key);
				}

				if (ApplyException(lines, row, columns, exception.SourceCandidate, exception.AuditNotes))
				{
					changedRows++;
				}

				continue;
			}

			if (catalog == "Clothing.csv" && row.Get("status") == UnverifiedStatus)
			{
				const string source = "No exact style match for this clothing definition in the imported Quaternius Modular Men/Women meshes; explicit Task 018 exception.";
				const string notes = "Task 018 exception: no sufficiently matching garment mesh for this style or variant; remains UNVERIFIED without a prefab GUID.";

				if (ApplyException(lines, row, columns, source, notes))
				{
					changedRows++;
				}

				clothingExceptionCount++;
			}
		}

		if (updatedBindings.Count != 64 || updatedExceptions.Count != foodExceptions.Length || clothingExceptionCount != 7)
		{
			throw new InvalidOperationException("Unexpected demo binding coverage: updated=" + updatedBindings.Count + ", food exceptions=" + updatedExceptions.Count + ", clothing exceptions=" + clothingExceptionCount);
		}

		string updatedText = string.Join("\n", lines);
		CsvTable verifiedTable = CsvTable.Parse("AssetBindings", updatedText);

		if (verifiedTable.Issues.Count > 0)
		{
			throw new InvalidOperationException("Updated AssetBindings.csv has parse issues: " + verifiedTable.Issues[0].Message);
		}

		int demoRows = 0;
		int verifiedRows = 0;
		int documentedExceptions = 0;

		foreach (CsvRow row in verifiedTable.Rows)
		{
			if (row.Get("edition") != "demo")
			{
				continue;
			}

			demoRows++;

			if (row.Get("status") == VerifiedStatus)
			{
				verifiedRows++;
			}
			else if (row.Get("status") == UnverifiedStatus && row.Get("audit_notes").StartsWith("Task 018 exception:", StringComparison.Ordinal))
			{
				documentedExceptions++;
			}
			else
			{
				throw new InvalidOperationException("Demo binding is neither verified nor documented: " + row.Get("logical_id"));
			}
		}

		if (demoRows != 85 || verifiedRows != 77 || documentedExceptions != 8)
		{
			throw new InvalidOperationException("Unexpected final counts: demo=" + demoRows + ", verified=" + verifiedRows + ", exceptions=" + documentedExceptions);
		}

		return updatedText;
	}

	private static string UpdateClothingCatalog(string original, IReadOnlyList<string> verifiedIds, out int changedRows)
	{
		CsvTable table = CsvTable.Parse("Clothing", original);

		if (table.Issues.Count > 0)
		{
			throw new InvalidOperationException("Clothing.csv has parse issues: " + table.Issues[0].Message);
		}

		Dictionary<string, int> columns = ColumnMap(table.Header);

		foreach (string column in new[] { "id", "edition", "asset_status", "asset_source_candidate" })
		{
			if (!columns.ContainsKey(column))
			{
				throw new InvalidOperationException("Clothing.csv is missing column " + column);
			}
		}

		HashSet<string> expectedIds = new HashSet<string>(verifiedIds);
		HashSet<string> foundIds = new HashSet<string>();
		string[] lines = original.Split('\n');
		changedRows = 0;

		foreach (CsvRow row in table.Rows)
		{
			if (row.Get("edition") != "demo" || !expectedIds.Contains(row.Get("id")))
			{
				continue;
			}

			string id = row.Get("id");

			if (!foundIds.Add(id))
			{
				throw new InvalidOperationException("Duplicate demo clothing definition: " + id);
			}

			string[] cells = ReadClothingCells(lines, row, columns);
			string sourcePath = LifeSim.Editor.Clothing.ClothingPrefabBuilder.SourcePathForId(id);
			string status = cells[columns["asset_status"]];
			string sourceCandidate = cells[columns["asset_source_candidate"]];

			if (status == VerifiedStatus && sourceCandidate == sourcePath)
			{
				continue;
			}

			if (status != UnverifiedStatus || sourceCandidate != "Quaternius modular characters or verified compatible preset")
			{
				throw new InvalidOperationException("Refusing to overwrite an existing clothing asset decision: " + id);
			}

			cells[columns["asset_status"]] = VerifiedStatus;
			cells[columns["asset_source_candidate"]] = sourcePath;
			WriteCells(lines, row.Line, cells);
			changedRows++;
		}

		if (foundIds.Count != expectedIds.Count)
		{
			throw new InvalidOperationException("Not all approved clothing definitions were found: " + foundIds.Count + "/" + expectedIds.Count);
		}

		string updatedText = string.Join("\n", lines);
		CsvTable updatedTable = CsvTable.Parse("Clothing", updatedText);

		if (updatedTable.Issues.Count > 0)
		{
			throw new InvalidOperationException("Updated Clothing.csv has parse issues: " + updatedTable.Issues[0].Message);
		}

		int demoRows = 0;
		int verifiedRows = 0;
		int unverifiedRows = 0;

		foreach (CsvRow row in updatedTable.Rows)
		{
			if (row.Get("edition") != "demo")
			{
				continue;
			}

			demoRows++;
			string id = row.Get("id");

			if (expectedIds.Contains(id))
			{
				if (row.Get("asset_status") != VerifiedStatus || row.Get("asset_source_candidate") != LifeSim.Editor.Clothing.ClothingPrefabBuilder.SourcePathForId(id))
				{
					throw new InvalidOperationException("Verified clothing catalog status does not match the prefab source: " + id);
				}

				verifiedRows++;
			}
			else if (row.Get("asset_status") == UnverifiedStatus)
			{
				unverifiedRows++;
			}
			else
			{
				throw new InvalidOperationException("Unmatched demo clothing must remain UNVERIFIED: " + id);
			}
		}

		if (demoRows != 22 || verifiedRows != 15 || unverifiedRows != 7)
		{
			throw new InvalidOperationException("Unexpected Clothing.csv coverage: demo=" + demoRows + ", verified=" + verifiedRows + ", unverified=" + unverifiedRows);
		}

		return updatedText;
	}

	private static string[] ReadClothingCells(string[] lines, CsvRow row, Dictionary<string, int> columns)
	{
		int lineIndex = row.Line - 1;

		if (lineIndex < 0 || lineIndex >= lines.Length)
		{
			throw new InvalidOperationException("Clothing CSV line is outside the source file: " + row.Line);
		}

		string line = lines[lineIndex];
		string lineEnding = line.EndsWith("\r", StringComparison.Ordinal) ? "\r" : string.Empty;
		string content = lineEnding.Length == 0 ? line : line.Substring(0, line.Length - 1);
		string[] cells = ParseCsvLine(content);

		if (cells.Length != columns.Count || cells[columns["id"]] != row.Get("id"))
		{
			throw new InvalidOperationException("Clothing CSV row no longer matches parsed source at line " + row.Line);
		}

		return cells;
	}

	private static bool ApplyVerifiedUpdate(string[] lines, CsvRow row, Dictionary<string, int> columns, BindingUpdate update)
	{
		string[] cells = ReadCells(lines, row, columns);
		string existingGuid = cells[columns["prefab_guid"]];
		string existingStatus = cells[columns["status"]];

		if (existingStatus == VerifiedStatus)
		{
			if (existingGuid == update.Guid && cells[columns["license_record"]] == update.LicenseRecord && cells[columns["asset_path"]] == update.AssetPath && cells[columns["source_candidate"]] == update.SourceCandidate && cells[columns["audit_notes"]] == update.AuditNotes)
			{
				return false;
			}

			throw new InvalidOperationException("Refusing to overwrite an existing verified binding: " + Key(update.Catalog, update.Id));
		}

		if (existingStatus != UnverifiedStatus || existingGuid.Length > 0 || cells[columns["license_record"]].Length > 0)
		{
			throw new InvalidOperationException("Unexpected existing binding state: " + Key(update.Catalog, update.Id));
		}

		cells[columns["source_candidate"]] = update.SourceCandidate;
		cells[columns["prefab_guid"]] = update.Guid;
		cells[columns["license_record"]] = update.LicenseRecord;
		cells[columns["status"]] = VerifiedStatus;
		cells[columns["asset_path"]] = update.AssetPath;
		cells[columns["audit_notes"]] = update.AuditNotes;
		WriteCells(lines, row.Line, cells);

		return true;
	}

	private static bool ApplyException(string[] lines, CsvRow row, Dictionary<string, int> columns, string sourceCandidate, string auditNotes)
	{
		string[] cells = ReadCells(lines, row, columns);

		if (cells[columns["status"]] != UnverifiedStatus || cells[columns["prefab_guid"]].Length > 0 || cells[columns["license_record"]].Length > 0)
		{
			throw new InvalidOperationException("Refusing to replace an already-bound exception row: " + row.Get("logical_id"));
		}

		if (cells[columns["source_candidate"]] == sourceCandidate && cells[columns["audit_notes"]] == auditNotes && cells[columns["runtime_gate"]] == DisabledRuntimeGate)
		{
			return false;
		}

		cells[columns["source_candidate"]] = sourceCandidate;
		cells[columns["audit_notes"]] = auditNotes;
		cells[columns["runtime_gate"]] = DisabledRuntimeGate;
		WriteCells(lines, row.Line, cells);

		return true;
	}

	private static string[] ReadCells(string[] lines, CsvRow row, Dictionary<string, int> columns)
	{
		int lineIndex = row.Line - 1;

		if (lineIndex < 0 || lineIndex >= lines.Length)
		{
			throw new InvalidOperationException("CSV line is outside the source file: " + row.Line);
		}

		string line = lines[lineIndex];
		string lineEnding = line.EndsWith("\r", StringComparison.Ordinal) ? "\r" : string.Empty;
		string content = lineEnding.Length == 0 ? line : line.Substring(0, line.Length - 1);
		string[] cells = ParseCsvLine(content);

		if (cells.Length != columns.Count || cells[columns["logical_id"]] != row.Get("logical_id"))
		{
			throw new InvalidOperationException("CSV row no longer matches parsed source at line " + row.Line);
		}

		return cells;
	}

	private static void WriteCells(string[] lines, int lineNumber, string[] cells)
	{
		int lineIndex = lineNumber - 1;
		string line = lines[lineIndex];
		string lineEnding = line.EndsWith("\r", StringComparison.Ordinal) ? "\r" : string.Empty;
		lines[lineIndex] = SerializeCsvLine(cells) + lineEnding;
	}

	private static string UpdateRegister(string original, Dictionary<string, string> fields, out bool changed)
	{
		return UpdateRegister(original, fields, new Dictionary<string, string>(), out changed);
	}

	private static string UpdateRegister(string original, Dictionary<string, string> fields, Dictionary<string, string> allowedPreviousValues, out bool changed)
	{
		CsvTable table = CsvTable.Parse("ASSET_REGISTER", original);

		if (table.Issues.Count > 0)
		{
			throw new InvalidOperationException("ASSET_REGISTER.csv has parse issues: " + table.Issues[0].Message);
		}

		CsvRow matchingRow = null;
		int matchingRows = 0;

		foreach (KeyValuePair<string, string> field in fields)
		{
			if (!table.HasColumn(field.Key))
			{
				throw new InvalidOperationException("ASSET_REGISTER.csv is missing column " + field.Key);
			}
		}

		foreach (CsvRow row in table.Rows)
		{
			if (row.Get("pack") != fields["pack"])
			{
				continue;
			}

			matchingRows++;
			matchingRow = row;
		}

		if (matchingRows > 1)
		{
			throw new InvalidOperationException("Duplicate ASSET_REGISTER row for " + fields["pack"]);
		}

		if (matchingRows == 1)
		{
			Dictionary<string, int> columns = ColumnMap(table.Header);
			string[] existingCells = ReadRegisterCells(original, matchingRow, columns);
			bool rowChanged = false;

			foreach (KeyValuePair<string, string> field in fields)
			{
				string currentValue = existingCells[columns[field.Key]];

				if (currentValue == field.Value)
				{
					continue;
				}

				if (!allowedPreviousValues.TryGetValue(field.Key, out string previousValue) || currentValue != previousValue)
				{
					throw new InvalidOperationException("Conflicting ASSET_REGISTER row for " + fields["pack"] + ": " + field.Key);
				}

				existingCells[columns[field.Key]] = field.Value;
				rowChanged = true;
			}

			if (!rowChanged)
			{
				changed = false;

				return original;
			}

			string[] lines = original.Split('\n');
			WriteCells(lines, matchingRow.Line, existingCells);
			string updatedText = string.Join("\n", lines);
			CsvTable rewrittenTable = CsvTable.Parse("ASSET_REGISTER", updatedText);

			if (rewrittenTable.Issues.Count > 0 || rewrittenTable.Rows.Count != table.Rows.Count)
			{
				throw new InvalidOperationException("Updated ASSET_REGISTER.csv did not validate.");
			}

			changed = true;

			return updatedText;
		}

		List<string> cells = new List<string>();

		foreach (string column in table.Header)
		{
			cells.Add(fields.TryGetValue(column, out string value) ? value : string.Empty);
		}

		string newline = original.Contains("\r\n") ? "\r\n" : "\n";
		bool hasTrailingNewline = original.EndsWith("\n", StringComparison.Ordinal);
		string appended = original + (hasTrailingNewline ? string.Empty : newline) + SerializeCsvLine(cells.ToArray());

		if (hasTrailingNewline)
		{
			appended += newline;
		}

		CsvTable updatedTable = CsvTable.Parse("ASSET_REGISTER", appended);

		if (updatedTable.Issues.Count > 0 || updatedTable.Rows.Count != table.Rows.Count + 1)
		{
			throw new InvalidOperationException("Updated ASSET_REGISTER.csv did not validate.");
		}

		changed = true;

		return appended;
	}

	private static string[] ReadRegisterCells(string original, CsvRow row, Dictionary<string, int> columns)
	{
		string[] lines = original.Split('\n');
		int lineIndex = row.Line - 1;

		if (lineIndex < 0 || lineIndex >= lines.Length)
		{
			throw new InvalidOperationException("ASSET_REGISTER line is outside the source file: " + row.Line);
		}

		string line = lines[lineIndex];
		string lineEnding = line.EndsWith("\r", StringComparison.Ordinal) ? "\r" : string.Empty;
		string content = lineEnding.Length == 0 ? line : line.Substring(0, line.Length - 1);
		string[] cells = ParseCsvLine(content);

		if (cells.Length != columns.Count || cells[columns["pack"]] != row.Get("pack"))
		{
			throw new InvalidOperationException("ASSET_REGISTER row no longer matches parsed source at line " + row.Line);
		}

		return cells;
	}

	private static Dictionary<string, string> FoodRegisterFields()
	{
		return new Dictionary<string, string>
		{
			{ "priority", "P0" },
			{ "pack", "Grab3D CC0 Food selected models" },
			{ "author", "Grab3D" },
			{ "official_url", "https://grab3d.com/" },
			{ "page_license", "CC0 1.0" },
			{ "edition", "Free individual FBX subset" },
			{ "page_count_note", "8 selected FBX files; 13,595,504 bytes aggregate; full kits not downloaded" },
			{ "page_checked", "2026-12-09" },
			{ "archive_downloaded", "No; individual FBX files were already present; no archive downloaded by agent" },
			{ "archive_hash_or_version", "No archive; individual SHA-256 hashes are recorded in AssetAudit_001.md" },
			{ "actual_license", "CC0 1.0" },
			{ "license_file", Grab3DFoodLicensePath },
			{ "import_path", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Food/" },
			{ "asset_clip_audit", "8 selected FBX models used by mapped food prefabs; materials, bounds and anchors tested; visual review NOT RUN" },
			{ "status", "LICENSE_FILE_PRESENT" }
		};
	}

	private static Dictionary<string, string> FoodRegisterPreviousFields()
	{
		return new Dictionary<string, string>
		{
			{ "asset_clip_audit", "8 FBX models used by 20 food prefabs; materials, bounds and anchors tested; visual review NOT RUN" }
		};
	}

	private static Dictionary<string, string> PropsRegisterFields()
	{
		return new Dictionary<string, string>
		{
			{ "priority", "P0" },
			{ "pack", "Grab3D CC0 Props selected models" },
			{ "author", "Grab3D" },
			{ "official_url", "https://grab3d.com/" },
			{ "page_license", "CC0 1.0" },
			{ "edition", "Free individual FBX subset" },
			{ "page_count_note", "3 selected FBX files; 4,590,196 bytes aggregate; full kits not downloaded" },
			{ "page_checked", "2026-12-09" },
			{ "archive_downloaded", "No; individual FBX files were already present; no archive downloaded by agent" },
			{ "archive_hash_or_version", "No archive; individual SHA-256 hashes are recorded in AssetAudit_001.md" },
			{ "actual_license", "CC0 1.0" },
			{ "license_file", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Smartphone/License.txt; Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Wall Clock/License.txt; Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Cash Register/License.txt" },
			{ "import_path", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/" },
			{ "asset_clip_audit", "3 FBX models used by phone_basic, clock_wall and cash_register prefabs; materials, bounds and anchors tested; visual review NOT RUN" },
			{ "status", "LICENSE_FILE_PRESENT" }
		};
	}

	private static Dictionary<string, string> KenneyFoodRegisterFields()
	{
		return new Dictionary<string, string>
		{
			{ "priority", "P0" },
			{ "pack", "Kenney Food Kit 2.0" },
			{ "author", "Kenney" },
			{ "official_url", "https://kenney.nl/assets/food-kit" },
			{ "page_license", "CC0 1.0" },
			{ "edition", "Free Food Kit 2.0" },
			{ "page_count_note", "1 sandwich model; FBX 47,888 bytes; archive 4,606,270 bytes; only FBX, colormap and license imported" },
			{ "page_checked", "2026-12-09" },
			{ "archive_downloaded", "Yes; ZIP kept outside the repository and not committed" },
			{ "archive_hash_or_version", "SHA-256 CDAD90853682499B94C9FDA2F87678B24BFD8F3264E0ED323F6B6A27FD7C6F6F" },
			{ "actual_license", "CC0 1.0" },
			{ "license_file", KenneyFoodLicensePath },
			{ "import_path", "Assets/ThirdPartyAssets/Packs/Kenney Food Kit/" },
			{ "asset_clip_audit", "1 sandwich FBX used by the sandwich food prefab; material, bounds and anchors tested; visual review NOT RUN" },
			{ "status", "LICENSE_FILE_PRESENT" }
		};
	}

	private static BindingUpdate[] BuildVerifiedBindings()
	{
		const string clothingLicenseRecord = "CC0-1.0; Ultimate Modular Men/License.txt (AssetAudit_001)";
		const string sandwichLicenseRecord = "CC0-1.0; Kenney Food Kit 2.0/License.txt (Task018)";
		const string foodNotes = "Prefab renderer, material, scale, ground contact and anchors pass FoodAssetsTests; scene placement and visual review NOT RUN.";
		List<BindingUpdate> updates = new List<BindingUpdate>();
		updates.AddRange(FurnitureBindings());
		updates.AddRange(FoodBindings());

		foreach (string id in LifeSim.Editor.Clothing.ClothingPrefabBuilder.VerifiedIds())
		{
			string prefabPath = LifeSim.Editor.Clothing.ClothingPrefabBuilder.PrefabPath(id);
			string sourcePath = LifeSim.Editor.Clothing.ClothingPrefabBuilder.SourcePathForId(id);
			string colorHex = LifeSim.Editor.Clothing.ClothingPrefabBuilder.ColorHexForId(id);
			string sourceCandidate = sourcePath + "; primary material " + LifeSim.Editor.Clothing.ClothingPrefabBuilder.SourceMaterialNameForId(id);

			if (colorHex.Length > 0)
			{
				sourceCandidate += "; project material variant " + LifeSim.Editor.Clothing.ClothingPrefabBuilder.VariantMaterialPath(id);
			}

			string auditNotes = "Skinned " + LifeSim.Editor.Clothing.ClothingPrefabBuilder.SlotForId(id) + " mesh matches the shared 62-bone rig by bone order; prefab and palette material pass ClothingAssetsTests; runtime equipping and visual review NOT RUN.";
			updates.Add(new BindingUpdate("Clothing.csv", id, prefabPath, AssetDatabase.AssetPathToGUID(prefabPath), sourceCandidate, LifeSim.Editor.Clothing.ClothingPrefabBuilder.LicensePath, clothingLicenseRecord, auditNotes));
		}

		string sandwichPrefabPath = LifeSim.Editor.Food.FoodPrefabBuilder.PrefabPath("sandwich");
		string sandwichGuid = AssetDatabase.AssetPathToGUID(sandwichPrefabPath);

		if (string.IsNullOrEmpty(sandwichGuid))
		{
			throw new InvalidOperationException("Sandwich prefab is missing: " + sandwichPrefabPath);
		}

		updates.Add(new BindingUpdate("Food.csv", "sandwich", sandwichPrefabPath, sandwichGuid, "Kenney Food Kit 2.0/Models/FBX format/sandwich.fbx", KenneyFoodLicensePath, sandwichLicenseRecord, foodNotes));

		return updates.ToArray();
	}

	private static BindingUpdate[] FurnitureBindings()
	{
		const string houseRecord = "CC0-1.0; Ultimate House Interior Pack/License.txt (AssetAudit_001)";
		const string sushiRecord = "CC0-1.0; Sushi Restaurant Kit/License.txt (AssetAudit_001)";
		const string propsRecord = "CC0-1.0; Grab3D CC0 Props (Task018)";
		const string itemNotes = "Prefab renderers, materials, scale, ground contact and declared anchors pass FurnitureAssetsTests; scene placement, A/B review and interactions NOT RUN.";

		return new[]
		{
			new BindingUpdate("Items.csv", "bed_comfort", "Assets/_Project/Prefabs/Furniture/bed_comfort.prefab", "688e3fd455ae7ce4da9947968142d317", "Ultimate House Interior Pack/FBX/Bed_Single.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "chair_padded", "Assets/_Project/Prefabs/Furniture/chair_padded.prefab", "c681d0c25d314554381082180d3f505c", "Ultimate House Interior Pack/FBX/Chair_2.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "armchair_basic", "Assets/_Project/Prefabs/Furniture/armchair_basic.prefab", "2281463a3e186434fa983c13b3929ca5", "Ultimate House Interior Pack/FBX/Couch_Small2.fbx; documented single-seat couch equivalent; local scale 0.5", HouseLicensePath, houseRecord, "Documented single-seat couch equivalent; renderer, material, scale, ground contact and anchors pass FurnitureAssetsTests; visual likeness and scene placement NOT RUN."),
			new BindingUpdate("Items.csv", "table_coffee", "Assets/_Project/Prefabs/Furniture/table_coffee.prefab", "2cc5e825d2a9f064fa8996f6f4424023", "Ultimate House Interior Pack/FBX/Table_RoundSmall2.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "nightstand", "Assets/_Project/Prefabs/Furniture/nightstand.prefab", "2a2bdc87b3f6c264d85618d06909e65d", "Ultimate House Interior Pack/FBX/NightStand_2.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "dresser", "Assets/_Project/Prefabs/Furniture/dresser.prefab", "a8f8f356e63b3cd42b0309f18457f171", "Ultimate House Interior Pack/FBX/Drawer_1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "bookshelf_basic", "Assets/_Project/Prefabs/Furniture/bookshelf_basic.prefab", "e1422d15d91a403488d6fc88dcd1dfa5", "Ultimate House Interior Pack/FBX/Bookshelf.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "shelf_wall", "Assets/_Project/Prefabs/Furniture/shelf_wall.prefab", "66d434e67db42b24592191e73b5db551", "Sushi Restaurant Kit/Environment/FBX/Wall_Shelves.fbx; local scale 0.5", SushiLicensePath, sushiRecord, itemNotes),
			new BindingUpdate("Items.csv", "counter_basic", "Assets/_Project/Prefabs/Furniture/counter_basic.prefab", "b53cc2b7fee7dbc48a9b754b3d797dea", "Ultimate House Interior Pack/FBX/Kitchen_Cabinet1.fbx; countertop equivalent; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "sink_kitchen", "Assets/_Project/Prefabs/Furniture/sink_kitchen.prefab", "eb0ffc7ccbaa44a40903bbc961d8a3a8", "Ultimate House Interior Pack/FBX/Kitchen_Sink.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "shower_basic", "Assets/_Project/Prefabs/Furniture/shower_basic.prefab", "585ed2c6eca5eef46a5c343f3cd53578", "Ultimate House Interior Pack/FBX/Bathroom_Shower1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "toilet_basic", "Assets/_Project/Prefabs/Furniture/toilet_basic.prefab", "fb72624bbdde00e40b5d27ea89fc1b9b", "Ultimate House Interior Pack/FBX/Bathroom_Toilet.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "sink_bath", "Assets/_Project/Prefabs/Furniture/sink_bath.prefab", "b8fa58a5a34ecb44e9fc22505fa826b7", "Ultimate House Interior Pack/FBX/Bathroom_Sink.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "mirror_basic", "Assets/_Project/Prefabs/Furniture/mirror_basic.prefab", "0ddffcad30ebfd146b06d458a1555e4d", "Ultimate House Interior Pack/FBX/Bathroom_Mirror1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "phone_basic", "Assets/_Project/Prefabs/Furniture/phone_basic.prefab", "7814503cf669aad48b1ef0fb16065e1e", "Grab3D CC0 Props/Smartphone/smartphone.fbx", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Smartphone/License.txt", propsRecord + "; Smartphone/License.txt", itemNotes),
			new BindingUpdate("Items.csv", "lamp_basic", "Assets/_Project/Prefabs/Furniture/lamp_basic.prefab", "b4d45997ced0e2d4b921a5af53a014b3", "Ultimate House Interior Pack/FBX/Light_Desk.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "lamp_floor", "Assets/_Project/Prefabs/Furniture/lamp_floor.prefab", "e6408317427f12e4fba114a0b2ff46d2", "Ultimate House Interior Pack/FBX/Light_Floor1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "lamp_ceiling", "Assets/_Project/Prefabs/Furniture/lamp_ceiling.prefab", "cc35096e631f736478bb77aa7a8f1a57", "Ultimate House Interior Pack/FBX/Light_Ceiling1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "plant_large", "Assets/_Project/Prefabs/Furniture/plant_large.prefab", "d410c2b832a4d5e4384fe0749d802dbf", "Ultimate House Interior Pack/FBX/Houseplant_4.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "rug_small", "Assets/_Project/Prefabs/Furniture/rug_small.prefab", "7f649c86d2a9d0b42be55ec8047fae23", "Ultimate House Interior Pack/FBX/Carpet_1.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "painting", "Assets/_Project/Prefabs/Furniture/painting.prefab", "447a13aa6c1851a43bcf669943b7419a", "Sushi Restaurant Kit/Decoration/FBX/Decoration_Painting.fbx; local scale 0.5", SushiLicensePath, sushiRecord, itemNotes),
			new BindingUpdate("Items.csv", "clock_wall", "Assets/_Project/Prefabs/Furniture/clock_wall.prefab", "43d143c2964495d49bb3eeffa320adbf", "Grab3D CC0 Props/Wall Clock/wall-clock.fbx", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Wall Clock/License.txt", propsRecord + "; Wall Clock/License.txt", itemNotes),
			new BindingUpdate("Items.csv", "curtain", "Assets/_Project/Prefabs/Furniture/curtain.prefab", "f186be89c167f5c448a41df1019e0214", "Ultimate House Interior Pack/FBX/Curtains_Double.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "bin", "Assets/_Project/Prefabs/Furniture/bin.prefab", "cbb72f837bc31314894eaba69d5285aa", "Ultimate House Interior Pack/FBX/Trashcan_Cylindric.fbx; local scale 0.5", HouseLicensePath, houseRecord, itemNotes),
			new BindingUpdate("Items.csv", "bench_public", "Assets/_Project/Prefabs/Furniture/bench_public.prefab", "3b3771a557d96254aab3f9945d0be3bd", "Sushi Restaurant Kit/Environment/FBX/Environment_Bench.fbx; local scale 0.5", SushiLicensePath, sushiRecord, itemNotes),
			new BindingUpdate("Items.csv", "cafe_counter", "Assets/_Project/Prefabs/Furniture/cafe_counter.prefab", "deed05aafac77b1468185f0d803a09f9", "Sushi Restaurant Kit/Environment/FBX/Environment_Counter_Straight.fbx; local scale 0.5", SushiLicensePath, sushiRecord, itemNotes),
			new BindingUpdate("Items.csv", "shop_shelf", "Assets/_Project/Prefabs/Furniture/shop_shelf.prefab", "e6d3d84bd50527d4fab5ce7fbcb9a99f", "Sushi Restaurant Kit/Environment/FBX/Wall_Shelves.fbx; local scale 0.5", SushiLicensePath, sushiRecord, itemNotes),
			new BindingUpdate("Items.csv", "cash_register", "Assets/_Project/Prefabs/Furniture/cash_register.prefab", "4384586e9a8412644ada84bd74e8c149", "Grab3D CC0 Props/Cash Register/cash-register.fbx", "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/Cash Register/License.txt", propsRecord + "; Cash Register/License.txt", itemNotes)
		};
	}

	private static BindingUpdate[] FoodBindings()
	{
		const string sushiRecord = "CC0-1.0; Sushi Restaurant Kit/License.txt (AssetAudit_001)";
		const string foodRecord = "CC0-1.0; Ultimate Food Pack/License.txt (AssetAudit_001)";
		const string grabFoodRecord = "CC0-1.0; Grab3D CC0 Food/License.txt (Task018)";
		const string foodNotes = "Prefab renderers, materials, scale, ground contact and declared anchors pass FoodAssetsTests; scene placement and visual review NOT RUN.";

		return new[]
		{
			new BindingUpdate("Food.csv", "bread", "Assets/_Project/Prefabs/Food/bread.prefab", "1b3e487c506c45640a508567daab0278", "Ultimate Food Pack/FBX/Bread.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "eggs", "Assets/_Project/Prefabs/Food/eggs.prefab", "33518086049d74f47bae2dcc4e086795", "Ultimate Food Pack/FBX/Egg_Whole.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "milk", "Assets/_Project/Prefabs/Food/milk.prefab", "1dd975f1eca45cd4cb205b7e180b90af", "Grab3D CC0 Food/milk-bottle.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "cheese", "Assets/_Project/Prefabs/Food/cheese.prefab", "cf5df69fb2ad1ba4d90b5941c6c57bf7", "Ultimate Food Pack/FBX/Cheese_Singles.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "tomato", "Assets/_Project/Prefabs/Food/tomato.prefab", "910abf29298f728409ab10c9b9d3af85", "Ultimate Food Pack/FBX/Tomato.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "lettuce", "Assets/_Project/Prefabs/Food/lettuce.prefab", "2489c3c2f8b2eee42961257f81d22cf6", "Ultimate Food Pack/FBX/Lettuce.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "apple", "Assets/_Project/Prefabs/Food/apple.prefab", "1fffc95879765f144b3975505fbb591d", "Ultimate Food Pack/FBX/Apple.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "potato", "Assets/_Project/Prefabs/Food/potato.prefab", "ae60f3a1a658d3d4faeba1f43b4dcb6d", "Grab3D CC0 Food/potato.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "rice", "Assets/_Project/Prefabs/Food/rice.prefab", "85163fd3411764447a5995f9e9b556b4", "Sushi Restaurant Kit/Food/FBX/FoodIngredient_Rice.fbx; local scale 0.5", SushiLicensePath, sushiRecord, foodNotes),
			new BindingUpdate("Food.csv", "chicken", "Assets/_Project/Prefabs/Food/chicken.prefab", "b407efa0639258146ad864b36b63cf41", "Ultimate Food Pack/FBX/ChickenLeg.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "water", "Assets/_Project/Prefabs/Food/water.prefab", "be20992c85de3ef45a69d1920a8be140", "Grab3D CC0 Food/water-bottle-pack.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "juice", "Assets/_Project/Prefabs/Food/juice.prefab", "62943ce3f7ae25a48b8f5e6aa66b22d5", "Grab3D CC0 Food/juice-carton.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "omelette", "Assets/_Project/Prefabs/Food/omelette.prefab", "5961232d7733cb344a2a1748cdd916a3", "Ultimate Food Pack/FBX/Egg_Fried.fbx; accepted fried-egg equivalent", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "salad", "Assets/_Project/Prefabs/Food/salad.prefab", "6d02055a032b2be469ddc11b2f7a1a2f", "Grab3D CC0 Food/salad-bowl.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "pasta_meal", "Assets/_Project/Prefabs/Food/pasta_meal.prefab", "bec12bb4b6c939b4b9b37541ce9809f2", "Grab3D CC0 Food/pasta-plate.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "rice_chicken", "Assets/_Project/Prefabs/Food/rice_chicken.prefab", "8adba0b576853c14bb3374b060383870", "Composite: Sushi bowl and rice with Ultimate Food chicken leg", SushiLicensePath, sushiRecord + "; Ultimate Food Pack/License.txt (AssetAudit_001)", "Composite display using bowl, rice and chicken-leg parts; material, scale, ground contact and anchors pass FoodAssetsTests; assembled visual review NOT RUN."),
			new BindingUpdate("Food.csv", "potato_meal", "Assets/_Project/Prefabs/Food/potato_meal.prefab", "24cddb6376042c1459589be2c08a9403", "Composite: Ultimate Food Pack plate and fries", UltimateFoodLicensePath, foodRecord, "Documented prepared-potato equivalent using a plate and fries; material, scale, ground contact and anchors pass FoodAssetsTests; visual plating review NOT RUN."),
			new BindingUpdate("Food.csv", "burger", "Assets/_Project/Prefabs/Food/burger.prefab", "02c40898e87320e44afccfb6bc0d9aa7", "Ultimate Food Pack/FBX/Burger.fbx", UltimateFoodLicensePath, foodRecord, foodNotes),
			new BindingUpdate("Food.csv", "coffee", "Assets/_Project/Prefabs/Food/coffee.prefab", "c08718fb426d2eb4880e475a2200f637", "Grab3D CC0 Food/coffee-cup-saucer.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes),
			new BindingUpdate("Food.csv", "tea", "Assets/_Project/Prefabs/Food/tea.prefab", "61a482e0d8d656145b63a19d982a8092", "Grab3D CC0 Food/tea-cup.fbx", Grab3DFoodLicensePath, grabFoodRecord, foodNotes)
		};
	}

	private static ExceptionUpdate[] FoodExceptions()
	{
		return new[]
		{
			new ExceptionUpdate("Food.csv", "pasta", "No exact dry-pasta model was found in the imported or approved packs; explicit Task 018 exception.", "Task 018 exception: no exact dry-pasta model candidate; remains UNVERIFIED without a prefab GUID pending asset approval.")
		};
	}

	private static string Key(string catalog, string id)
	{
		return catalog + "|" + id;
	}

	private static Dictionary<string, int> ColumnMap(IReadOnlyList<string> header)
	{
		Dictionary<string, int> columns = new Dictionary<string, int>();

		for (int index = 0; index < header.Count; index++)
		{
			columns.Add(header[index], index);
		}

		return columns;
	}

	private static string[] ParseCsvLine(string line)
	{
		List<string> cells = new List<string>();
		StringBuilder field = new StringBuilder();
		bool inQuotes = false;

		for (int index = 0; index < line.Length; index++)
		{
			char character = line[index];

			if (inQuotes)
			{
				if (character == '"' && index + 1 < line.Length && line[index + 1] == '"')
				{
					field.Append('"');
					index++;
				}
				else if (character == '"')
				{
					inQuotes = false;
				}
				else
				{
					field.Append(character);
				}
			}
			else if (character == '"' && field.Length == 0)
			{
				inQuotes = true;
			}
			else if (character == ',')
			{
				cells.Add(field.ToString());
				field.Clear();
			}
			else
			{
				field.Append(character);
			}
		}

		if (inQuotes)
		{
			throw new InvalidOperationException("CSV row contains an unclosed quoted field.");
		}

		cells.Add(field.ToString());

		return cells.ToArray();
	}

	private static string SerializeCsvLine(IReadOnlyList<string> cells)
	{
		List<string> encoded = new List<string>();

		foreach (string cell in cells)
		{
			if (cell.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
			{
				encoded.Add("\"" + cell.Replace("\"", "\"\"") + "\"");
			}
			else
			{
				encoded.Add(cell);
			}
		}

		return string.Join(",", encoded);
	}

	private static string ReadUtf8(string path, out bool hasBom)
	{
		byte[] bytes = File.ReadAllBytes(path);
		hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
		int offset = hasBom ? 3 : 0;

		return new UTF8Encoding(false).GetString(bytes, offset, bytes.Length - offset);
	}
}