using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Editor.World
{
	public sealed class TownMaterialLibrary
	{
		private const int TextureSize = 512;
		private const float LeafAlphaCutoff = 0.4f;
		private const string NatureTextures = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/FBX (Unity)/";

		private readonly string _folder;
		private readonly Shader _lit;
		private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
		private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

		public TownMaterialLibrary(string folder)
		{
			_folder = folder;
			_lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("URP Lit shader missing.");
			PaintTextures();
		}

		public Material Siding(int rgb) => Surface("Siding", rgb, "Siding", 0.8f, 0.12f);

		public Material Shingles(int rgb) => Surface("Shingles", rgb, "Shingles", 1.6f, 0.08f);

		public Material Brick(int rgb) => Surface("Brick", rgb, "Brick", 1.2f, 0.05f);

		public Material Planks(int rgb) => Surface("Planks", rgb, "Planks", 1.2f, 0.15f);

		public Material Paving(int rgb) => Surface("Paving", rgb, "Paving", 1.8f, 0.08f);

		public Material Asphalt(int rgb) => Surface("Asphalt", rgb, "Asphalt", 5f, 0.06f);

		public Material Hedge(int rgb) => Surface("Hedge", rgb, "Hedge", 1.3f, 0.05f);

		public Material Plain(int rgb, float smoothness = 0.15f) => Surface("Plain", rgb, null, 1f, smoothness);

		public Material Lawn(int rgb)
		{
			Material material = Surface("Lawn", rgb, "Grass", 2.6f, 0.02f);
			material.SetTexture("_DetailAlbedoMap", _textures["GrassMacro"]);
			material.SetTextureScale("_DetailAlbedoMap", Vector2.one / 46f);
			material.SetFloat("_DetailAlbedoMapScale", 1f);
			material.EnableKeyword("_DETAIL_MULX2");
			material.SetFloat("_SpecularHighlights", 0f);
			material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");

			return material;
		}

		public Material StripedPaper(int rgb) => Surface("StripedPaper", rgb, "StripedPaper", 0.8f, 0.05f);

		public Material FloralPaper(int rgb) => Surface("FloralPaper", rgb, "FloralPaper", 0.8f, 0.05f);

		public Material WallTiles(int rgb) => Surface("WallTiles", rgb, "WallTiles", 0.8f, 0.55f);

		public Material PoolTiles(int rgb) => Surface("PoolTiles", rgb, "PoolTiles", 2.4f, 0.4f);

		public Material Water(int rgb, float opacity)
		{
			Material material = Surface("Water", rgb, null, 3f, 0.94f);
			Color color = ColorOf(rgb);
			color.a = opacity;
			material.SetColor("_BaseColor", color);
			material.SetTexture("_BumpMap", _textures["Ripples"]);
			material.SetTextureScale("_BaseMap", Vector2.one / 3f);
			material.SetFloat("_BumpScale", 0.5f);
			material.EnableKeyword("_NORMALMAP");
			MakeTransparent(material);

			return material;
		}

		public Material ClearGlass(int rgb, float opacity)
		{
			Material material = Surface("ClearGlass", rgb, null, 1f, 0.92f);
			Color color = ColorOf(rgb);
			color.a = opacity;
			material.SetColor("_BaseColor", color);
			MakeTransparent(material);

			return material;
		}

		private static void MakeTransparent(Material material)
		{
			material.SetFloat("_Surface", 1f);
			material.SetFloat("_ZWrite", 0f);
			material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
			material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
			material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
			material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
			material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
			material.SetOverrideTag("RenderType", "Transparent");
			material.renderQueue = (int)RenderQueue.Transparent;
		}

		public Material Glow(int rgb, float strength)
		{
			Material material = Surface("Glow", rgb, null, 1f, 0.4f);
			material.EnableKeyword("_EMISSION");
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
			material.SetColor("_EmissionColor", ColorOf(rgb).linear * strength);

			return material;
		}

		public Material Foliage(string source, int rgb, bool recolor)
		{
			string key = "Foliage_" + source + "_" + rgb.ToString("X6");

			if (_materials.TryGetValue(key, out Material cached))
			{
				return cached;
			}

			Texture2D texture = SourceTexture(source);

			if (recolor)
			{
				texture = Neutral(source, texture);
			}

			Material material = Open(key);
			material.SetTexture("_BaseMap", texture);
			material.SetColor("_BaseColor", ColorOf(rgb));
			material.SetFloat("_AlphaClip", 1f);
			material.SetFloat("_Cutoff", LeafAlphaCutoff);
			material.EnableKeyword("_ALPHATEST_ON");
			material.SetFloat("_Cull", (float)CullMode.Off);
			material.doubleSidedGI = true;
			material.renderQueue = (int)RenderQueue.AlphaTest;
			material.SetFloat("_Smoothness", 0f);
			material.SetFloat("_SpecularHighlights", 0f);
			material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
			material.SetFloat("_EnvironmentReflections", 0f);
			material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
			Finish(material);

			return material;
		}

		private Material Surface(string kind, int rgb, string texture, float tile, float smoothness)
		{
			string key = kind + "_" + rgb.ToString("X6");

			if (_materials.TryGetValue(key, out Material cached))
			{
				return cached;
			}

			Material material = Open(key);
			material.SetColor("_BaseColor", ColorOf(rgb));
			material.SetFloat("_Smoothness", smoothness);

			if (texture != null)
			{
				material.SetTexture("_BaseMap", _textures[texture]);
				material.SetTextureScale("_BaseMap", Vector2.one / tile);
			}

			Finish(material);

			return material;
		}

		private Material Open(string key)
		{
			string path = _folder + "/Materials/" + key + ".mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (material == null)
			{
				material = new Material(_lit);
				AssetDatabase.CreateAsset(material, path);
			}

			_materials.Add(key, material);

			return material;
		}

		private static void Finish(Material material)
		{
			material.enableInstancing = true;
			EditorUtility.SetDirty(material);
		}

		private static Color ColorOf(int rgb)
		{
			return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
		}

		private static Texture2D SourceTexture(string materialName)
		{
			foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { NatureTextures.TrimEnd('/') }))
			{
				foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
				{
					if (asset is GameObject part && part.TryGetComponent(out MeshRenderer renderer))
					{
						foreach (Material candidate in renderer.sharedMaterials)
						{
							if (candidate != null && candidate.name == materialName && candidate.mainTexture is Texture2D texture)
							{
								return texture;
							}
						}
					}
				}
			}

			throw new InvalidOperationException("No source texture for nature material " + materialName + ".");
		}

		private Texture2D Neutral(string name, Texture2D source)
		{
			string path = _folder + "/Textures/" + name + "_Neutral.png";

			if (_textures.TryGetValue(path, out Texture2D cached))
			{
				return cached;
			}

			RenderTexture buffer = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			RenderTexture previous = RenderTexture.active;
			Graphics.Blit(source, buffer);
			RenderTexture.active = buffer;
			Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
			copy.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(buffer);
			Color[] pixels = copy.GetPixels();
			float brightest = 0.01f;

			foreach (Color pixel in pixels)
			{
				if (pixel.a > LeafAlphaCutoff)
				{
					brightest = Mathf.Max(brightest, pixel.maxColorComponent);
				}
			}

			for (int index = 0; index < pixels.Length; index++)
			{
				float value = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(pixels[index].maxColorComponent / brightest));
				pixels[index] = new Color(value, value, value, pixels[index].a);
			}

			copy.SetPixels(pixels);
			Texture2D saved = Save(path, copy, true);
			_textures.Add(path, saved);

			return saved;
		}

		private void PaintTextures()
		{
			Paint("Siding", (u, v) =>
			{
				float lap = Mathf.Repeat(v * 4f, 1f);
				float shade = lap < 0.06f ? 0.68f : Mathf.Lerp(1f, 0.9f, lap);

				return shade * Mathf.Lerp(0.98f, 1f, Noise(u, v, 32, 11));
			});
			Paint("Shingles", (u, v) => Course(u, v, 8, 4, 0.05f, 0.72f, 23));
			Paint("Brick", (u, v) => Course(u, v, 8, 3, 0.09f, 0.8f, 31));
			Paint("Planks", (u, v) =>
			{
				float board = v * 8f;
				float gap = Mathf.Repeat(board, 1f);
				float tone = Mathf.Lerp(0.84f, 1f, Hash(Mathf.FloorToInt(board), 3, 41));
				float grain = Mathf.Lerp(0.93f, 1f, Noise(u * 0.5f, v * 6f, 16, 43));

				return gap < 0.07f ? 0.55f : tone * grain;
			});
			Paint("Paving", (u, v) =>
			{
				float x = Mathf.Repeat(u * 3f, 1f);
				float y = Mathf.Repeat(v * 3f, 1f);
				bool joint = x < 0.03f || y < 0.03f;
				float tone = Mathf.Lerp(0.9f, 1f, Hash(Mathf.FloorToInt(u * 3f), Mathf.FloorToInt(v * 3f), 53));

				return joint ? 0.74f : tone * Mathf.Lerp(0.95f, 1f, Noise(u, v, 64, 59));
			});
			Paint("Asphalt", (u, v) => 0.84f + 0.1f * Noise(u, v, 128, 61) + 0.06f * Noise(u, v, 6, 67));
			Paint("Grass", (u, v) => 0.74f + 0.16f * Noise(u, v, 96, 71) + 0.1f * Noise(u, v, 20, 73));
			Paint("GrassMacro", (u, v) => Mathf.LinearToGammaSpace(0.4f + 0.13f * Noise(u, v, 5, 79) + 0.07f * Noise(u, v, 17, 83)));
			Paint("PoolTiles", (u, v) =>
			{
				bool grout = Mathf.Repeat(u * 12f, 1f) < 0.07f || Mathf.Repeat(v * 12f, 1f) < 0.07f;
				float web = 1f - Mathf.Abs(Noise(u, v, 7, 101) * 0.65f + Noise(u, v, 15, 103) * 0.35f - 0.5f) * 11f;

				return (grout ? 0.68f : 0.78f) + 0.22f * Mathf.Clamp01(web);
			});
			Paint("StripedPaper", (u, v) =>
			{
				float stripe = Mathf.Repeat(u * 5f, 1f);
				bool isPinstripe = stripe > 0.72f && stripe < 0.77f;

				return isPinstripe ? 0.72f : stripe < 0.5f ? 0.86f : 1f;
			});
			Paint("FloralPaper", (u, v) => Mathf.Min(Blossom(u, v), Blossom(u + 0.25f, v + 0.25f)));
			Paint("WallTiles", (u, v) =>
			{
				float x = Mathf.Repeat(u * 6f, 1f);
				float y = Mathf.Repeat(v * 6f, 1f);
				float tone = Mathf.Lerp(0.93f, 1f, Hash(Mathf.FloorToInt(u * 6f), Mathf.FloorToInt(v * 6f), 113));

				return x < 0.05f || y < 0.05f ? 0.78f : tone;
			});
			Paint("Ripples", (u, v) => Noise(u, v, 9, 107) * 0.6f + Noise(u, v, 21, 109) * 0.4f);
			TextureImporter ripples = (TextureImporter)AssetImporter.GetAtPath(_folder + "/Textures/Ripples.png");

			if (ripples.textureType != TextureImporterType.NormalMap)
			{
				ripples.textureType = TextureImporterType.NormalMap;
				ripples.convertToNormalmap = true;
				ripples.heightmapScale = 0.06f;
				ripples.SaveAndReimport();
			}

			Paint("Hedge", (u, v) =>
			{
				float leaves = Noise(u, v, 40, 89) * 0.6f + Noise(u, v, 18, 97) * 0.4f;

				return Mathf.Lerp(0.5f, 1.05f, Mathf.SmoothStep(0.2f, 0.75f, leaves));
			});
		}

		private static float Blossom(float u, float v)
		{
			float x = Mathf.Repeat(u * 2f, 1f) - 0.5f;
			float y = Mathf.Repeat(v * 2f, 1f) - 0.5f;
			float radius = Mathf.Sqrt(x * x + y * y);
			float petals = 0.13f + 0.05f * Mathf.Cos(Mathf.Atan2(y, x) * 5f);

			if (radius < 0.045f)
			{
				return 1f;
			}

			if (radius < petals)
			{
				return 0.74f;
			}

			bool isLeaf = Mathf.Abs(y + 0.2f) < 0.035f * (1f - Mathf.Abs(x) / 0.2f) && Mathf.Abs(x) < 0.2f;

			return isLeaf ? 0.84f : 1f;
		}

		private void Paint(string name, Func<float, float, float> shade)
		{
			string path = _folder + "/Textures/" + name + ".png";
			Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

			if (existing != null)
			{
				_textures.Add(name, existing);

				return;
			}

			Texture2D canvas = new Texture2D(TextureSize, TextureSize, TextureFormat.RGB24, false);

			for (int y = 0; y < TextureSize; y++)
			{
				for (int x = 0; x < TextureSize; x++)
				{
					float value = Mathf.Clamp01(shade((x + 0.5f) / TextureSize, (y + 0.5f) / TextureSize));
					canvas.SetPixel(x, y, new Color(value, value, value));
				}
			}

			_textures.Add(name, Save(path, canvas, false));
		}

		private static Texture2D Save(string path, Texture2D canvas, bool cutout)
		{
			File.WriteAllBytes(path, canvas.EncodeToPNG());
			UnityEngine.Object.DestroyImmediate(canvas);
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
			TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
			importer.anisoLevel = 6;
			importer.wrapMode = TextureWrapMode.Repeat;
			importer.alphaIsTransparency = cutout;
			importer.mipMapsPreserveCoverage = cutout;
			importer.alphaTestReferenceValue = LeafAlphaCutoff;
			importer.SaveAndReimport();

			return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
		}

		private static float Course(float u, float v, int rows, int columns, float joint, float darkest, int seed)
		{
			float row = v * rows;
			int rowIndex = Mathf.FloorToInt(row);
			float column = u * columns + (rowIndex % 2) * 0.5f;
			int columnIndex = Mathf.FloorToInt(column) % columns;
			bool gap = Mathf.Repeat(row, 1f) < joint * 1.6f || Mathf.Repeat(column, 1f) < joint * 0.6f;
			float tone = Mathf.Lerp(darkest, 1f, Hash(columnIndex, rowIndex, seed));

			return gap ? darkest * 0.72f : tone;
		}

		private static float Noise(float u, float v, int cells, int seed)
		{
			float x = Mathf.Repeat(u, 1f) * cells;
			float y = Mathf.Repeat(v, 1f) * cells;
			int left = Mathf.FloorToInt(x);
			int bottom = Mathf.FloorToInt(y);
			float blendX = Mathf.SmoothStep(0f, 1f, x - left);
			float blendY = Mathf.SmoothStep(0f, 1f, y - bottom);
			float low = Mathf.Lerp(Hash(left % cells, bottom % cells, seed), Hash((left + 1) % cells, bottom % cells, seed), blendX);
			float high = Mathf.Lerp(Hash(left % cells, (bottom + 1) % cells, seed), Hash((left + 1) % cells, (bottom + 1) % cells, seed), blendX);

			return Mathf.Lerp(low, high, blendY);
		}

		private static float Hash(int x, int y, int seed)
		{
			unchecked
			{
				uint value = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
				value = (value ^ (value >> 13)) * 1274126177u;
				value ^= value >> 16;

				return (value & 0xFFFFFF) / (float)0xFFFFFF;
			}
		}
	}
}
