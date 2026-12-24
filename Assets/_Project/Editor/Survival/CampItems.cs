using System;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal static class CampItems
	{
		private const string NatureModels = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/FBX (Unity)/";
		private const string PropModels = "Assets/ThirdPartyAssets/Packs/Fantasy Props MegaKit[Standard]/FBX/";
		private const string FirePrefab = "Assets/ThirdPartyAssets/Effects/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab";
		private const float RopeRadius = 0.012f;
		private const float FacingBack = 180f;

		public static void BuildFire(CampAssembly camp)
		{
			const int StoneCount = 9;
			Transform stones = camp.Part("Stones");

			for (int index = 0; index < StoneCount; index++)
			{
				float angle = index * 360f / StoneCount;
				Vector3 foot = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 0.37f;
				camp.Place(stones, NatureModels + "Rock_Medium_" + (index % 3 + 1) + ".fbx", foot, 0.068f + index % 2 * 0.008f, angle * 2.3f);
			}

			camp.Part("State_Laid", sketch => DrawBranches(sketch, camp.Materials.Bark));
			Transform burning = camp.Part("State_Burning", sketch =>
			{
				sketch.EndMaterial = camp.Materials.Charred;
				DrawBranches(sketch, camp.Materials.Charred);
			});
			AddFlames(burning);
			Transform embers = camp.Part("State_Embers", sketch => DrawEmbers(sketch, camp.Materials));
			burning.gameObject.SetActive(false);
			embers.gameObject.SetActive(false);
			camp.Post(Vector3.zero, 0.48f, 0.96f);
			camp.Anchor("approach", new Vector3(0f, 0f, 0.85f), FacingBack);
			camp.Anchor("cook", new Vector3(0f, 0.5f, 0f), 0f);

			for (int index = 0; index < 4; index++)
			{
				float yaw = 45f + index * 90f;
				camp.Anchor("sit_" + (index + 1), Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.5f, yaw + FacingBack);
			}
		}

		private static void AddFlames(Transform parent)
		{
			GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefab);

			if (source == null)
			{
				throw new InvalidOperationException("Fire effect not found: " + FirePrefab);
			}

			GameObject flames = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
			flames.transform.localPosition = Vector3.up * 0.06f;
			flames.transform.localScale = Vector3.one * 0.5f;

			foreach (ParticleSystem particles in flames.GetComponentsInChildren<ParticleSystem>())
			{
				ParticleSystem.MainModule main = particles.main;
				main.scalingMode = ParticleSystemScalingMode.Hierarchy;
				main.startSize3D = true;
				main.startSizeX = new ParticleSystem.MinMaxCurve(0.7f, 1f);
				main.startSizeY = new ParticleSystem.MinMaxCurve(1.3f, 1.9f);
				main.startSizeZ = 1f;
				ParticleSystem.EmissionModule emission = particles.emission;
				emission.rateOverTime = 4f;
				ParticleSystem.ShapeModule shape = particles.shape;
				shape.shapeType = ParticleSystemShapeType.Cone;
				shape.angle = 4f;
				shape.radius = 0.2f;
				shape.position = Vector3.zero;
				shape.rotation = Vector3.zero;
				shape.scale = Vector3.one;
			}

			Light glow = new GameObject("Glow").AddComponent<Light>();
			glow.transform.SetParent(parent, false);
			glow.transform.localPosition = Vector3.up * 0.7f;
			glow.type = LightType.Point;
			glow.color = new Color(1f, 0.55f, 0.28f);
			glow.intensity = 1.2f;
			glow.range = 5f;
			glow.shadows = LightShadows.None;
		}

		private static void DrawBranches(CampMeshSketch sketch, Material bark)
		{
			for (int index = 0; index < 5; index++)
			{
				Quaternion turn = Quaternion.Euler(0f, index * 72f + 10f, 0f);
				sketch.Pole(bark, turn * new Vector3(0f, 0.03f, 0.25f), turn * new Vector3(0.03f, 0.5f, -0.05f), 0.036f, 0.024f, 0.02f, 8);
			}

			for (int index = 0; index < 4; index++)
			{
				Quaternion turn = Quaternion.Euler(0f, index * 47f, 0f);
				sketch.Pole(bark, turn * new Vector3(0.02f, 0.025f + index * 0.02f, -0.2f), turn * new Vector3(0f, 0.025f + index * 0.02f, 0.2f), 0.02f, 0.015f, 0.01f, 7);
			}
		}

		private static void DrawEmbers(CampMeshSketch sketch, CampMaterials materials)
		{
			sketch.EndMaterial = materials.Charred;

			for (int index = 0; index < 7; index++)
			{
				Quaternion turn = Quaternion.Euler(0f, index * 53f, 0f);
				float height = 0.03f + index % 3 * 0.025f;
				sketch.Pole(materials.Charred, turn * new Vector3(0.03f, height, -0.17f), turn * new Vector3(0.05f, height + 0.02f, 0.18f), 0.032f, 0.022f, 0.012f, 7);
				Vector3 coal = turn * new Vector3(0.12f, 0.02f, 0.02f);
				sketch.Tube(materials.Ember, materials.Ember, new[] { coal, coal + Vector3.up * 0.03f, coal + Vector3.up * 0.05f }, new[] { 0.045f, 0.04f, 0.018f }, 6);
			}
		}

		public static void BuildLeanTo(CampAssembly camp)
		{
			const float Side = 1.35f;
			const float FrontZ = 1f;
			const float BackZ = -1.05f;
			const float FrontHeight = 2.05f;
			const float BackHeight = 1f;
			CampMaterials materials = camp.Materials;

			camp.Part("Frame", sketch =>
			{
				foreach (float x in new[] { -Side, Side })
				{
					sketch.Pole(materials.Bark, new Vector3(x, 0f, FrontZ), new Vector3(x, FrontHeight + 0.1f, FrontZ), 0.055f, 0.045f, 0.02f);
					sketch.Pole(materials.Bark, new Vector3(x, 0f, BackZ), new Vector3(x, BackHeight + 0.1f, BackZ), 0.055f, 0.045f, 0.015f);
					sketch.Pole(materials.Bark, new Vector3(x * 1.05f, 0.3f, FrontZ + 0.03f), new Vector3(x * 1.05f, BackHeight - 0.15f, BackZ), 0.035f, 0.03f, 0.02f);
					sketch.Coil(materials.Rope, new Vector3(x, FrontHeight - 0.09f, FrontZ), new Vector3(x, FrontHeight + 0.05f, FrontZ), 0.06f, RopeRadius, 5f);
					sketch.Coil(materials.Rope, new Vector3(x, BackHeight - 0.09f, BackZ), new Vector3(x, BackHeight + 0.05f, BackZ), 0.06f, RopeRadius, 5f);
				}

				sketch.Pole(materials.Bark, new Vector3(-1.5f, FrontHeight, FrontZ + 0.07f), new Vector3(1.5f, FrontHeight, FrontZ + 0.07f), 0.05f, 0.042f, 0.02f);
				sketch.Pole(materials.Bark, new Vector3(1.5f, BackHeight, BackZ - 0.07f), new Vector3(-1.5f, BackHeight, BackZ - 0.07f), 0.05f, 0.042f, 0.02f);
			});

			camp.Part("Canopy", sketch => sketch.Cloth(materials.Canvas, (u, v) =>
			{
				float z = Mathf.Lerp(1.25f, -1.25f, v);
				float share = Mathf.InverseLerp(FrontZ, BackZ, z);
				float slope = (FrontHeight - BackHeight) / (FrontZ - BackZ);
				float sag = Mathf.Sin(share * Mathf.PI) * (0.05f + 0.09f * Mathf.Sin(u * Mathf.PI));
				float fold = 0.012f * Mathf.Sin(u * Mathf.PI * 8f) * (0.4f + v);

				return new Vector3(Mathf.Lerp(-1.44f, 1.44f, u), BackHeight + (z - BackZ) * slope + 0.16f - sag + fold, z);
			}, 28, 20, 0.018f, false));

			foreach (float x in new[] { -Side, Side })
			{
				camp.Post(new Vector3(x, 0f, FrontZ), 0.08f, FrontHeight);
				camp.Post(new Vector3(x, 0f, BackZ), 0.08f, BackHeight);
			}

			camp.Anchor("approach", new Vector3(0f, 0f, 1.7f), FacingBack);
			camp.Anchor("shelter_1", new Vector3(-0.65f, 0f, 0f), 0f);
			camp.Anchor("shelter_2", new Vector3(0.65f, 0f, 0f), 0f);
		}

		public static void BuildWaterCollector(CampAssembly camp)
		{
			const float Side = 0.72f;
			const float ClothHeight = 1.25f;
			const float DrainHeight = 0.62f;
			CampMaterials materials = camp.Materials;

			camp.Part("Frame", sketch =>
			{
				foreach (float x in new[] { -Side, Side })
				{
					foreach (float z in new[] { -Side, Side })
					{
						sketch.Pole(materials.Bark, new Vector3(x, 0f, z), new Vector3(x, 1.4f, z), 0.042f, 0.032f, 0.015f);
						sketch.Coil(materials.Rope, new Vector3(x, ClothHeight - 0.06f, z), new Vector3(x, ClothHeight + 0.05f, z), 0.045f, RopeRadius, 4f);
					}
				}
			});

			camp.Part("Funnel", sketch => sketch.Cloth(materials.Canvas, (u, v) =>
			{
				float angle = u * Mathf.PI * 2f;
				float x = Mathf.Cos(angle);
				float z = Mathf.Sin(angle);
				float reach = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
				float corner = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) / reach;
				Vector3 rim = new Vector3(x / reach * Side, ClothHeight - 0.13f * (1f - corner * corner), z / reach * Side);
				rim.x *= 1f - 0.09f * (1f - corner);
				rim.z *= 1f - 0.09f * (1f - corner);
				Vector3 drain = new Vector3(x * 0.045f, DrainHeight, z * 0.045f);
				Vector3 point = Vector3.Lerp(rim, drain, v);
				point.y = Mathf.Lerp(rim.y, DrainHeight, Mathf.Pow(v, 1.25f));

				return point;
			}, 48, 14, 0.014f, true));

			Transform bucket = camp.Part("Bucket");
			camp.Place(bucket, PropModels + "Bucket_Wooden_1.fbx", Vector3.zero, 1.35f, 30f);
			camp.Part("Water", bucket, Vector3.up * 0.2f, sketch => sketch.Tube(materials.Water, materials.Water,
				new[] { new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.2f, 0f) }, new[] { 0.17f, 0.17f }, 20));

			foreach (float x in new[] { -Side, Side })
			{
				camp.Post(new Vector3(x, 0f, -Side), 0.06f, 1.4f);
				camp.Post(new Vector3(x, 0f, Side), 0.06f, 1.4f);
			}

			camp.Post(Vector3.zero, 0.25f, 0.5f);
			camp.Anchor("approach", new Vector3(0f, 0f, 1.15f), FacingBack);
			camp.Anchor("collect", new Vector3(0f, 0.38f, 0f), 0f);
			camp.Anchor("water_level_min", new Vector3(0f, 0.05f, 0f), 0f);
			camp.Anchor("water_level_max", new Vector3(0f, 0.31f, 0f), 0f);
		}

		public static void BuildDryingRack(CampAssembly camp)
		{
			const float Side = 0.78f;
			const float TopHeight = 1.36f;
			const float LowHeight = 0.72f;
			const float LowDepth = 0.2f;
			CampMaterials materials = camp.Materials;

			camp.Part("Frame", sketch =>
			{
				foreach (float x in new[] { -Side, Side })
				{
					sketch.Pole(materials.Bark, new Vector3(x - 0.03f, 0f, 0.3f), new Vector3(x - 0.03f, 1.5f, -0.06f), 0.036f, 0.028f, 0.012f);
					sketch.Pole(materials.Bark, new Vector3(x + 0.03f, 0f, -0.3f), new Vector3(x + 0.03f, 1.5f, 0.06f), 0.036f, 0.028f, 0.012f);
					sketch.Coil(materials.Rope, new Vector3(x - 0.07f, 1.25f, 0f), new Vector3(x + 0.07f, 1.25f, 0f), 0.05f, RopeRadius, 5f);
				}
			});

			camp.Part("Bars", sketch =>
			{
				sketch.Pole(materials.Bark, new Vector3(-0.9f, TopHeight, 0f), new Vector3(0.9f, TopHeight, 0f), 0.026f, 0.022f, 0.012f, 8);
				sketch.Pole(materials.Bark, new Vector3(-0.9f, LowHeight, LowDepth), new Vector3(0.9f, LowHeight, LowDepth), 0.024f, 0.02f, 0.01f, 8);
				sketch.Pole(materials.Bark, new Vector3(0.9f, LowHeight, -LowDepth), new Vector3(-0.9f, LowHeight, -LowDepth), 0.024f, 0.02f, 0.01f, 8);
			});

			int slot = 1;

			foreach (Vector3 bar in new[] { new Vector3(0f, TopHeight, 0f), new Vector3(0f, LowHeight, LowDepth), new Vector3(0f, LowHeight, -LowDepth) })
			{
				foreach (float x in new[] { -0.45f, 0f, 0.45f })
				{
					camp.Anchor("hang_slot_" + slot, bar + new Vector3(x, -0.025f, 0f), 0f);
					slot++;
				}
			}

			camp.Block(new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.5f, 0.6f));
			camp.Anchor("approach", new Vector3(0f, 0f, 0.75f), FacingBack);
		}

		public static void BuildReceiverMast(CampAssembly camp)
		{
			CampMaterials materials = camp.Materials;

			camp.Part("Mast", sketch =>
			{
				sketch.Pole(materials.Bark, Vector3.zero, new Vector3(0f, 2.9f, 0f), 0.07f, 0.055f, 0.02f);
				sketch.Pole(materials.Bark, new Vector3(0.09f, 2.3f, 0f), new Vector3(0.05f, 5f, 0f), 0.048f, 0.03f, 0.02f);
				sketch.Coil(materials.Rope, new Vector3(0.045f, 2.38f, 0f), new Vector3(0.045f, 2.52f, 0f), 0.115f, RopeRadius, 5f);
				sketch.Coil(materials.Rope, new Vector3(0.045f, 2.7f, 0f), new Vector3(0.045f, 2.84f, 0f), 0.11f, RopeRadius, 5f);
				sketch.Pole(materials.Bark, new Vector3(-0.6f, 4.7f, 0.05f), new Vector3(0.7f, 4.7f, 0.05f), 0.026f, 0.022f, 0.01f, 8);
				sketch.Coil(materials.Rope, new Vector3(0.055f, 4.64f, 0.02f), new Vector3(0.055f, 4.76f, 0.02f), 0.055f, RopeRadius, 4f);
			});

			camp.Part("Guys", sketch =>
			{
				for (int index = 0; index < 3; index++)
				{
					Vector3 outward = Quaternion.Euler(0f, 30f + index * 120f, 0f) * Vector3.forward;
					sketch.Pole(materials.Bark, outward * 1.2f, outward * 1.3f + Vector3.up * 0.32f, 0.03f, 0.026f, 0.005f, 8);
					sketch.Rope(materials.Rope, outward * 0.05f + Vector3.up * 3.9f, outward * 1.27f + Vector3.up * 0.22f, 0.01f, 0.04f);
				}

				sketch.Coil(materials.Rope, new Vector3(0.065f, 3.84f, 0f), new Vector3(0.065f, 3.95f, 0f), 0.05f, RopeRadius, 4f);
			});

			camp.Part("Wire", sketch =>
			{
				sketch.Rope(materials.Wire, new Vector3(-0.57f, 4.73f, 0.05f), new Vector3(0.05f, 4.97f, 0f), 0.006f, 0.02f);
				sketch.Rope(materials.Wire, new Vector3(0.67f, 4.73f, 0.05f), new Vector3(0.05f, 4.97f, 0f), 0.006f, 0.02f);
				sketch.Coil(materials.Wire, new Vector3(0.05f, 4.95f, 0f), new Vector3(0.085f, 2.86f, 0f), 0.056f, 0.006f, 7f);
				sketch.Coil(materials.Wire, new Vector3(0.02f, 2.86f, 0f), new Vector3(0f, 1.1f, 0f), 0.08f, 0.006f, 6f);
				sketch.Plank(materials.Planks, new Vector3(0f, 0.95f, 0.085f), new Vector3(0f, 1.2f, 0.085f), Vector3.right, 0.16f, 0.035f);
				sketch.Coil(materials.Wire, new Vector3(-0.045f, 1.07f, 0.1f), new Vector3(-0.045f, 1.07f, 0.14f), 0.022f, 0.006f, 4f);
				sketch.Coil(materials.Wire, new Vector3(0.045f, 1.07f, 0.1f), new Vector3(0.045f, 1.07f, 0.14f), 0.022f, 0.006f, 4f);
			});

			camp.Post(Vector3.zero, 0.12f, 5f);
			camp.Anchor("approach", new Vector3(0f, 0f, 0.7f), FacingBack);
			camp.Anchor("wire_end", new Vector3(0f, 1.07f, 0.14f), 0f);
		}

		public static void BuildRaft(CampAssembly camp)
		{
			const float LogRadius = 0.165f;
			const float DeckTop = 0.51f;
			const float MastZ = 0.6f;
			CampMaterials materials = camp.Materials;

			camp.Part("Part_1_Logs", sketch =>
			{
				float[] beams = { -1.4f, 0.25f, 1.85f };

				for (int index = 0; index < 9; index++)
				{
					float x = (index - 4) * LogRadius * 2f;
					float shift = index % 3 * 0.09f;
					sketch.Pole(materials.Bark, new Vector3(x, LogRadius * 1.07f, -1.8f + shift), new Vector3(x, LogRadius * 1.07f, 2.08f + shift), LogRadius, LogRadius * 0.93f, 0f, 14);

					foreach (float z in beams)
					{
						sketch.Coil(materials.Rope, new Vector3(x - 0.05f, 0.385f, z), new Vector3(x + 0.05f, 0.385f, z), 0.075f, RopeRadius, 3f);
					}
				}

				foreach (float z in beams)
				{
					sketch.Pole(materials.Bark, new Vector3(-1.45f, 0.395f, z), new Vector3(1.45f, 0.395f, z), 0.066f, 0.06f, 0f);
				}
			});

			camp.Part("Part_2_Deck", sketch =>
			{
				for (int index = 0; index < 17; index++)
				{
					float z = -1.58f + index * 0.215f;
					float shift = (index * 7 % 5 - 2) * 0.02f;
					sketch.Plank(materials.Planks, new Vector3(-1.36f + shift, DeckTop - 0.0225f, z), new Vector3(1.36f + shift, DeckTop - 0.0225f, z), Vector3.forward, 0.2f, 0.045f);
				}
			});

			camp.Part("Part_3_MastStep", sketch =>
			{
				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Plank(materials.Planks, new Vector3(-0.45f, DeckTop + 0.06f, MastZ + side * 0.13f), new Vector3(0.45f, DeckTop + 0.06f, MastZ + side * 0.13f), Vector3.forward, 0.11f, 0.12f);
					sketch.Pole(materials.Bark, new Vector3(side * 0.6f, DeckTop, MastZ), new Vector3(side * 0.04f, 1.25f, MastZ), 0.04f, 0.034f, 0.01f);
					sketch.Pole(materials.Bark, new Vector3(0f, DeckTop, MastZ + side * 0.6f), new Vector3(0f, 1.25f, MastZ + side * 0.04f), 0.04f, 0.034f, 0.01f);
					sketch.Rope(materials.Rope, new Vector3(side * 0.04f, 3.38f, MastZ), new Vector3(side * 1.4f, 0.44f, -1.4f), 0.012f, 0.03f);
				}

				sketch.Pole(materials.Bark, new Vector3(0f, DeckTop, MastZ), new Vector3(0f, 3.55f, MastZ), 0.072f, 0.05f, 0f);
				sketch.Coil(materials.Rope, new Vector3(0f, 1.14f, MastZ), new Vector3(0f, 1.3f, MastZ), 0.095f, RopeRadius, 6f);
				sketch.Coil(materials.Rope, new Vector3(0f, 3.32f, MastZ), new Vector3(0f, 3.42f, MastZ), 0.062f, RopeRadius, 4f);
			});

			camp.Part("Part_4_Sail", camp.Model, new Vector3(0f, 0f, MastZ), sketch =>
			{
				const float SailZ = MastZ + 0.11f;
				sketch.Pole(materials.Bark, new Vector3(-1.15f, 3.2f, SailZ), new Vector3(1.15f, 3.2f, SailZ), 0.036f, 0.03f, 0.01f);
				sketch.Pole(materials.Bark, new Vector3(1.15f, 1.5f, SailZ), new Vector3(-1.15f, 1.5f, SailZ), 0.036f, 0.03f, 0.01f);
				sketch.Cloth(materials.Canvas, (u, v) => new Vector3(Mathf.Lerp(-1.02f, 1.02f, u) * (1f - 0.05f * Mathf.Sin(v * Mathf.PI)),
					Mathf.Lerp(1.52f, 3.18f, v), SailZ + 0.045f + 0.34f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI)), 22, 18, 0.016f, false);
				sketch.Coil(materials.Rope, new Vector3(0f, 3.14f, SailZ - 0.05f), new Vector3(0f, 3.26f, SailZ - 0.05f), 0.095f, RopeRadius, 4f);
				sketch.Coil(materials.Rope, new Vector3(0f, 1.44f, SailZ - 0.05f), new Vector3(0f, 1.56f, SailZ - 0.05f), 0.11f, RopeRadius, 4f);

				for (int index = 0; index < 7; index++)
				{
					float x = -0.96f + index * 0.32f;
					sketch.Coil(materials.Rope, new Vector3(x - 0.02f, 3.19f, SailZ + 0.015f), new Vector3(x + 0.02f, 3.19f, SailZ + 0.015f), 0.052f, 0.008f, 2f);
					sketch.Coil(materials.Rope, new Vector3(x - 0.02f, 1.51f, SailZ + 0.015f), new Vector3(x + 0.02f, 1.51f, SailZ + 0.015f), 0.052f, 0.008f, 2f);
				}
			});

			Vector3 oarPivot = new Vector3(0f, 1.12f, -1.5f);
			Transform rudder = camp.Part("Part_5_Rudder", sketch =>
			{
				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Pole(materials.Bark, new Vector3(side * 0.3f, DeckTop, -1.5f), new Vector3(side * 0.12f, 1.32f, -1.5f), 0.04f, 0.034f, 0.008f);
				}

				sketch.Pole(materials.Bark, new Vector3(-0.26f, 1.05f, -1.5f), new Vector3(0.26f, 1.05f, -1.5f), 0.032f, 0.03f, 0f);
				sketch.Coil(materials.Rope, new Vector3(-0.21f, 1.05f, -1.5f), new Vector3(-0.13f, 1.05f, -1.5f), 0.055f, RopeRadius, 3f);
				sketch.Coil(materials.Rope, new Vector3(0.13f, 1.05f, -1.5f), new Vector3(0.21f, 1.05f, -1.5f), 0.055f, RopeRadius, 3f);
			});
			camp.Part("Rudder_Oar", rudder, oarPivot, sketch =>
			{
				Vector3 along = new Vector3(0f, -0.97f, -0.86f);
				sketch.Pole(materials.Bark, oarPivot - along * 0.5f, oarPivot + along * 0.8f, 0.034f, 0.03f, 0f);
				sketch.Plank(materials.Planks, oarPivot + along * 0.5f + Vector3.right * 0.045f, oarPivot + along + Vector3.right * 0.045f, Vector3.Cross(along, Vector3.right), 0.27f, 0.035f);
				sketch.Coil(materials.Rope, oarPivot + along * 0.55f + Vector3.right * 0.02f, oarPivot + along * 0.63f + Vector3.right * 0.02f, 0.06f, 0.009f, 3f);
			});

			camp.Block(new Vector3(0f, DeckTop * 0.5f, 0.2f), new Vector3(2.97f, DeckTop, 4f));
			camp.Post(new Vector3(0f, DeckTop, MastZ), 0.1f, 3f);
			camp.Anchor("approach", new Vector3(1.9f, 0f, 0f), -90f);
			camp.Anchor("board", new Vector3(1f, DeckTop, 0f), -90f);
			camp.Anchor("steer", new Vector3(0.35f, DeckTop, -0.95f), 0f);
			camp.Anchor("sail_handle", new Vector3(0.7f, DeckTop, 0.35f), 0f);
			camp.Anchor("passenger_1", new Vector3(-0.4f, DeckTop, -0.85f), 0f);
			camp.Anchor("passenger_2", new Vector3(-0.9f, DeckTop, 0.3f), 0f);
			camp.Anchor("passenger_3", new Vector3(0.9f, DeckTop, 1.4f), 0f);
		}

		public static void BuildFishingRod(CampAssembly camp)
		{
			const int Steps = 14;
			const float HandleZ = -0.9f;
			const float Length = 1.8f;
			const float LineRadius = 0.0022f;
			CampMaterials materials = camp.Materials;
			StationMaterials metals = new StationMaterials();
			Vector3 tip = RodPoint(1f);

			camp.Part("Rod", sketch =>
			{
				Vector3[] path = new Vector3[Steps + 1];
				float[] radii = new float[Steps + 1];

				for (int index = 0; index <= Steps; index++)
				{
					float share = index / (float)Steps;
					path[index] = RodPoint(share);
					radii[index] = Mathf.Lerp(0.017f, 0.006f, share) * (index % 4 == 2 ? 1.1f : 1f);
				}

				sketch.Tube(materials.Bark, materials.EndGrain, path, radii, 10);
				sketch.Coil(materials.Rope, RodPoint(0.03f), RodPoint(0.17f), 0.019f, 0.0055f, 23f);
				sketch.Coil(metals.Ivory, RodPoint(0.21f), RodPoint(0.25f), 0.0185f, 0.0028f, 14f);
				sketch.Pole(materials.Bark, RodPoint(0.42f), RodPoint(0.42f) + new Vector3(0.022f, 0.012f, 0.03f), 0.006f, 0.004f, 0f, 7);
				sketch.Pole(materials.Bark, RodPoint(0.63f), RodPoint(0.63f) + new Vector3(-0.018f, 0.012f, 0.028f), 0.005f, 0.0035f, 0f, 7);

				foreach (float share in new[] { 0.34f, 0.55f, 0.77f, 0.985f })
				{
					Vector3 guide = RodPoint(share) + Vector3.up * 0.021f;
					sketch.Ring(metals.Brass, guide - Vector3.forward * 0.0015f, Vector3.forward, 0.006f, 0.0095f, 0.003f, 14);
					sketch.Coil(metals.Brass, RodPoint(share - 0.004f), RodPoint(share + 0.004f), Mathf.Lerp(0.018f, 0.007f, share), 0.0016f, 3f);
				}
			});

			camp.Part("Line_On_Rod", sketch =>
			{
				float[] guides = { 0.25f, 0.34f, 0.55f, 0.77f, 0.985f };

				for (int index = 0; index < guides.Length - 1; index++)
				{
					sketch.Rope(metals.Ivory, RodPoint(guides[index]) + Vector3.up * 0.02f, RodPoint(guides[index + 1]) + Vector3.up * 0.021f, LineRadius, 0f);
				}
			});

			camp.Part("Tackle_Stowed", sketch =>
			{
				Vector3 floatCenter = RodPoint(0.7f) + new Vector3(0.026f, 0.004f, 0f);
				Vector3 hook = RodPoint(0.3f) + new Vector3(0.022f, 0.016f, 0f);
				sketch.Rope(metals.Ivory, tip + Vector3.up * 0.018f, floatCenter + Vector3.forward * 0.045f, LineRadius, 0f);
				DrawFloat(sketch, metals, floatCenter, Vector3.forward);
				sketch.Rope(metals.Ivory, floatCenter - Vector3.forward * 0.045f, hook, LineRadius, 0.004f);
				DrawHook(sketch, metals.Steel, hook, Vector3.back, Vector3.left);
			});

			Transform cast = camp.Part("Tackle_Cast", camp.Model, tip, null);
			camp.Part("Line", cast, tip, sketch => sketch.Rope(metals.Ivory, tip, tip + Vector3.down, LineRadius, 0f));
			Vector3 bob = tip + Vector3.down;
			camp.Part("Float", cast, bob, sketch =>
			{
				DrawFloat(sketch, metals, bob, Vector3.up);
				sketch.Rope(metals.Ivory, bob - Vector3.up * 0.045f, bob - Vector3.up * 0.25f, LineRadius, 0f);
				DrawHook(sketch, metals.Steel, bob - Vector3.up * 0.25f, Vector3.down, Vector3.right);
			});
			cast.gameObject.SetActive(false);
			camp.Block(new Vector3(0f, 0.04f, HandleZ + Length * 0.5f), new Vector3(0.05f, 0.08f, Length));
			camp.Anchor("grip_right", RodPoint(0.1f), 0f);
			camp.Anchor("tip", tip, 0f);
		}

		private static Vector3 RodPoint(float share)
		{
			return new Vector3(0.012f * Mathf.Sin(share * 7f), 0.025f + 0.07f * share * share, -0.9f + 1.8f * share);
		}

		private static void DrawFloat(CampMeshSketch sketch, StationMaterials materials, Vector3 center, Vector3 up)
		{
			sketch.Lathe(materials.Ivory, center, up, new[] { new Vector2(0f, -0.026f), new Vector2(0.011f, -0.02f), new Vector2(0.019f, -0.008f), new Vector2(0.02f, 0f) }, 20);
			sketch.Lathe(materials.Red, center, up, new[] { new Vector2(0.02f, 0f), new Vector2(0.019f, 0.008f), new Vector2(0.011f, 0.02f), new Vector2(0f, 0.026f) }, 20);
			sketch.Drum(materials.Brass, center - up * 0.045f, center + up * 0.045f, 0.0035f, 0.001f, 10);
		}

		private static void DrawHook(CampMeshSketch sketch, Material material, Vector3 eye, Vector3 down, Vector3 side)
		{
			const int BendSteps = 10;
			const float Shank = 0.03f;
			const float Bend = 0.01f;
			Vector3[] path = new Vector3[BendSteps + 3];
			float[] radii = new float[path.Length];
			path[0] = eye;

			for (int index = 0; index <= BendSteps; index++)
			{
				float angle = Mathf.PI * index / BendSteps;
				path[index + 1] = eye + down * (Shank + Mathf.Sin(angle) * Bend) + side * (Bend - Mathf.Cos(angle) * Bend);
			}

			path[path.Length - 1] = eye + down * (Shank - 0.012f) + side * (Bend * 2f);

			for (int index = 0; index < radii.Length; index++)
			{
				radii[index] = index == radii.Length - 1 ? 0.0004f : 0.0018f;
			}

			sketch.Tube(material, material, path, radii, 8);
			sketch.Drum(material, eye - down * 0.003f, eye + down * 0.003f, 0.0035f, 0.0005f, 10);
		}
	}
}
