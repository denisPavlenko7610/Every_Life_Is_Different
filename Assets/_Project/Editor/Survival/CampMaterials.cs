using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Editor.Survival
{
	internal sealed class CampMaterials
	{
		public const string Folder = "Assets/_Project/Art/Materials/Survival";

		private const string NatureTextures = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/Textures/";
		private const float MatteSmoothness = 0.1f;
		private const float WaterSmoothness = 0.85f;

		private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
		private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
		private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
		private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
		private static readonly int Metallic = Shader.PropertyToID("_Metallic");
		private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

		public CampMaterials()
		{
			EndGrain = Existing("M_Survival_Village_WoodTrim");
			Planks = Existing("M_Survival_Village_WoodTrim_Wear");
			Bark = Ensure("M_Survival_Camp_Bark", NatureTextures + "Bark_NormalTree", new Color(1f, 1f, 0.94f), MatteSmoothness);
			Charred = Ensure("M_Survival_Camp_Charred", NatureTextures + "Bark_DeadTree", new Color(0.62f, 0.58f, 0.56f), MatteSmoothness);
			Canvas = Ensure("M_Survival_Camp_Canvas", null, new Color(0.88f, 0.82f, 0.68f), MatteSmoothness);
			Rope = Ensure("M_Survival_Camp_Rope", null, new Color(0.74f, 0.6f, 0.38f), MatteSmoothness);
			Wire = Ensure("M_Survival_Camp_Wire", null, new Color(0.55f, 0.32f, 0.2f), 0.45f);
			Water = Ensure("M_Survival_Camp_Water", null, new Color(0.36f, 0.62f, 0.7f), WaterSmoothness);
			Ember = Ensure("M_Survival_Camp_Ember", null, new Color(0.75f, 0.2f, 0.06f), MatteSmoothness);

			if (!Ember.IsKeywordEnabled("_EMISSION"))
			{
				Ember.EnableKeyword("_EMISSION");
				Ember.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
				Ember.SetColor(EmissionColor, new Color(1.9f, 0.45f, 0.08f));
				EditorUtility.SetDirty(Ember);
			}
		}

		public Material EndGrain { get; }

		public Material Planks { get; }

		public Material Bark { get; }

		public Material Charred { get; }

		public Material Canvas { get; }

		public Material Rope { get; }

		public Material Wire { get; }

		public Material Water { get; }

		public Material Ember { get; }

		private static Material Existing(string name)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));

			return material != null ? material : throw new InvalidOperationException("Material not found: " + PathOf(name));
		}

		public static Material Ensure(string name, string texture, Color color, float smoothness, float metallic = 0f, float glow = 0f)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));

			if (material != null)
			{
				return material;
			}

			material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			material.SetColor(BaseColor, color);
			material.SetFloat(Smoothness, smoothness);

			material.SetFloat(Metallic, metallic);

			if (glow > 0f)
			{
				material.EnableKeyword("_EMISSION");
				material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
				material.SetColor(EmissionColor, color * glow);
			}

			if (texture != null)
			{
				material.SetTexture(BaseMap, Texture(texture + ".png"));
				material.SetTexture(BumpMap, Texture(texture + "_Normal.png"));
				material.EnableKeyword("_NORMALMAP");
			}

			AssetDatabase.CreateAsset(material, PathOf(name));

			return material;
		}

		public static Material EnsureTransparent(string name, Color color, float smoothness)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));

			if (material != null)
			{
				return material;
			}

			material = Ensure(name, null, color, smoothness);
			material.SetFloat("_Surface", 1f);
			material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
			material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
			material.SetFloat("_ZWrite", 0f);
			material.SetOverrideTag("RenderType", "Transparent");
			material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
			material.renderQueue = (int)RenderQueue.Transparent;
			EditorUtility.SetDirty(material);

			return material;
		}

		private static Texture2D Texture(string path)
		{
			Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

			return texture != null ? texture : throw new InvalidOperationException("Texture not found: " + path);
		}

		private static string PathOf(string name)
		{
			return Folder + "/" + name + ".mat";
		}
	}
}
