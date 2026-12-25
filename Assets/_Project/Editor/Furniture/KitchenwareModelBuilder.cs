using System;
using LifeSim.Editor.Survival;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Furniture
{
	public static class KitchenwareModelBuilder
	{
		public const string MenuPath = "LifeSim/Furniture/Build Kitchenware Models";
		public const string OutputFolder = "Assets/_Project/Art/Kitchenware";
		public const string Kettle = "kettle";
		public const string TowelStack = "towel_stack";

		private const int BodySegments = 32;
		private const int FoldSegments = 8;
		private const float TowelWidth = 0.15f;
		private const float TowelDepth = 0.22f;
		private const float FoldHeight = 0.02f;
		private const float StripeOffset = 0.045f;
		private const float StripeWidth = 0.012f;
		private const float StripeRelief = 0.0006f;

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Kitchenware models cannot be built in Play mode.");

				return;
			}

			if (!AssetDatabase.IsValidFolder(OutputFolder))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Art", "Kitchenware");
			}

			Ensure(Kettle, DrawKettle);
			Ensure(TowelStack, DrawTowels);
			AssetDatabase.SaveAssets();
		}

		public static string ModelPath(string id)
		{
			return OutputFolder + "/" + id + "_model.prefab";
		}

		private static void Ensure(string id, Action<CampMeshSketch> draw)
		{
			if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(id)) != null)
			{
				return;
			}

			CampMeshSketch sketch = new CampMeshSketch(null, 0);
			draw(sketch);
			string meshPath = OutputFolder + "/" + id + "_mesh.asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

			if (mesh == null)
			{
				mesh = new Mesh { name = id + "_mesh" };
				sketch.WriteTo(mesh);
				AssetDatabase.CreateAsset(mesh, meshPath);
			}

			GameObject model = new GameObject(id + "_model");

			try
			{
				Material[] materials = new Material[sketch.Materials.Count];

				for (int index = 0; index < materials.Length; index++)
				{
					materials[index] = sketch.Materials[index];
				}

				model.AddComponent<MeshFilter>().sharedMesh = mesh;
				model.AddComponent<MeshRenderer>().sharedMaterials = materials;
				PrefabUtility.SaveAsPrefabAsset(model, ModelPath(id));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(model);
			}
		}

		private static void DrawKettle(CampMeshSketch sketch)
		{
			Material enamel = Paint("M_Kitchenware_Enamel", new Color(0.42f, 0.58f, 0.52f), 0.55f, 0f);
			Material dark = Paint("M_Kitchenware_Dark", new Color(0.13f, 0.13f, 0.14f), 0.35f, 0f);
			Material steel = Paint("M_Kitchenware_Steel", new Color(0.74f, 0.76f, 0.77f), 0.6f, 0.5f);
			Vector2[] body =
			{
				new Vector2(0f, 0.02f), new Vector2(0.066f, 0.02f), new Vector2(0.071f, 0.026f), new Vector2(0.072f, 0.045f), new Vector2(0.071f, 0.075f),
				new Vector2(0.068f, 0.105f), new Vector2(0.063f, 0.135f), new Vector2(0.056f, 0.162f), new Vector2(0.047f, 0.182f)
			};
			Vector2[] lid = { new Vector2(0.049f, 0.182f), new Vector2(0.047f, 0.189f), new Vector2(0.034f, 0.196f), new Vector2(0.016f, 0.2f), new Vector2(0f, 0.201f) };
			Vector3[] handle =
			{
				new Vector3(0f, 0.168f, 0.05f), new Vector3(0f, 0.18f, 0.074f), new Vector3(0f, 0.174f, 0.097f), new Vector3(0f, 0.15f, 0.108f),
				new Vector3(0f, 0.115f, 0.108f), new Vector3(0f, 0.08f, 0.098f), new Vector3(0f, 0.058f, 0.082f), new Vector3(0f, 0.05f, 0.066f)
			};
			Vector3[] spout = { new Vector3(0f, 0.112f, -0.054f), new Vector3(0f, 0.14f, -0.074f), new Vector3(0f, 0.166f, -0.088f), new Vector3(0f, 0.18f, -0.1f) };

			sketch.Drum(dark, Vector3.zero, Vector3.up * 0.019f, 0.075f, 0.004f, BodySegments);
			sketch.Lathe(enamel, Vector3.zero, Vector3.up, body, BodySegments);
			sketch.Lathe(steel, Vector3.zero, Vector3.up, lid, BodySegments);
			sketch.Drum(dark, Vector3.up * 0.199f, Vector3.up * 0.221f, 0.012f, 0.004f, 16);
			sketch.Tube(dark, dark, handle, new[] { 0.009f, 0.0095f, 0.0095f, 0.0095f, 0.0095f, 0.0095f, 0.009f, 0.008f }, 12);
			sketch.Tube(enamel, dark, spout, new[] { 0.022f, 0.017f, 0.014f, 0.0125f }, 14);
			sketch.Box(steel, new Vector3(0f, 0.024f, 0.076f), new Vector3(0.018f, 0.008f, 0.02f), 0.002f);
		}

		private static void DrawTowels(CampMeshSketch sketch)
		{
			Material cream = Paint("M_Kitchenware_TowelCream", new Color(0.93f, 0.89f, 0.8f), 0.05f, 0f);
			Material clay = Paint("M_Kitchenware_TowelClay", new Color(0.78f, 0.45f, 0.33f), 0.05f, 0f);
			Fold(sketch, cream, clay, 0, 0f);
			Fold(sketch, cream, clay, 1, 0.002f);
			Fold(sketch, clay, cream, 2, -0.004f);
			Fold(sketch, clay, cream, 3, -0.002f);
		}

		private static void Fold(CampMeshSketch sketch, Material cloth, Material stripe, int layer, float shift)
		{
			float half = TowelWidth * 0.5f;
			sketch.Prism(cloth, FoldProfile(layer, shift, 0f), -half, half);

			foreach (float side in new[] { -1f, 1f })
			{
				float middle = side * StripeOffset;
				sketch.Prism(stripe, FoldProfile(layer, shift, StripeRelief), middle - StripeWidth * 0.5f, middle + StripeWidth * 0.5f);
			}
		}

		private static Vector2[] FoldProfile(int layer, float shift, float relief)
		{
			float radius = FoldHeight * 0.5f;
			float middle = layer * FoldHeight + radius;
			float front = TowelDepth * 0.5f - radius + shift;
			float back = -TowelDepth * 0.5f + shift;
			Vector2[] profile = new Vector2[FoldSegments + 3];

			for (int index = 0; index <= FoldSegments; index++)
			{
				float angle = Mathf.PI * (index / (float)FoldSegments - 0.5f);
				profile[index] = new Vector2(front + Mathf.Cos(angle) * (radius + relief), Mathf.Max(0f, middle + Mathf.Sin(angle) * (radius + relief)));
			}

			profile[FoldSegments + 1] = new Vector2(back - relief, middle + radius + relief);
			profile[FoldSegments + 2] = new Vector2(back - relief, Mathf.Max(0f, middle - radius - relief));

			return profile;
		}

		private static Material Paint(string name, Color color, float smoothness, float metallic)
		{
			string path = OutputFolder + "/" + name + ".mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (material != null)
			{
				return material;
			}

			material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			material.SetColor("_BaseColor", color);
			material.SetFloat("_Smoothness", smoothness);
			material.SetFloat("_Metallic", metallic);
			AssetDatabase.CreateAsset(material, path);

			return material;
		}
	}
}
