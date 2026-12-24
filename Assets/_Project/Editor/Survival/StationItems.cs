using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal static class StationItems
	{
		private const float FacingBack = 180f;
		private const float BoltOffsetX = 0.06f;
		private const float BoltOffsetZ = 0.028f;
		private const float FlangeHeight = 0.015f;
		private const float PlugLength = 0.055f;
		private const float PinOffset = 0.012f;

		private static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };

		public static void BuildFork(CampAssembly station, int number)
		{
			const float ProngX = 0.05f;
			const float BendY = 0.17f;
			const float TopY = 0.6f;
			const float ProngRadius = 0.021f;
			const int BendSteps = 14;
			StationMaterials materials = new StationMaterials();

			station.Part("Fork", sketch =>
			{
				Vector3[] path = new Vector3[BendSteps + 3];
				float[] radii = new float[path.Length];
				path[0] = new Vector3(-ProngX, TopY, 0f);
				path[path.Length - 1] = new Vector3(ProngX, TopY, 0f);

				for (int index = 0; index <= BendSteps; index++)
				{
					float angle = Mathf.PI * (1f + index / (float)BendSteps);
					path[index + 1] = new Vector3(Mathf.Cos(angle) * ProngX, BendY + Mathf.Sin(angle) * ProngX, 0f);
				}

				for (int index = 0; index < radii.Length; index++)
				{
					radii[index] = ProngRadius;
				}

				sketch.Tube(materials.Steel, materials.Steel, path, radii, 18);
				sketch.Box(materials.Steel, new Vector3(0f, FlangeHeight * 0.5f, 0f), new Vector3(0.15f, FlangeHeight, 0.08f), 0.003f);
				sketch.Drum(materials.Steel, new Vector3(0f, FlangeHeight, 0f), new Vector3(0f, 0.125f, 0f), 0.02f, 0.002f, 18);
				sketch.Ring(materials.Brass, new Vector3(0f, 0.094f, 0f), Vector3.up, 0.018f, 0.027f, 0.012f, 18);
				sketch.Box(materials.Brass, new Vector3(0f, 0.054f, 0.018f), new Vector3(0.05f, 0.05f, 0.012f), 0.002f);
				DrawNumeral(sketch, materials.Rubber, new Vector3(0f, 0.054f, 0.0245f), 0.032f, number);
			});

			station.Block(new Vector3(0f, 0.3f, 0f), new Vector3(0.15f, 0.6f, 0.08f));
			station.Anchor("grip", new Vector3(0f, 0.3f, 0f), 0f);
		}

		public static void BuildConsole(CampAssembly station)
		{
			const float DeskTop = 0.79f;
			const float HousingTop = 1.28f;
			const float SlopeFront = 0.1f;
			const float SlopeBack = -0.12f;
			const float HousingBack = -0.43f;
			const float CradleZ = -0.27f;
			StationMaterials materials = new StationMaterials();

			station.Part("Desk", sketch =>
			{
				foreach (float side in new[] { -1f, 1f })
				{
					float x = side * 0.8f;
					sketch.Box(materials.Panel, new Vector3(x, 0.04f, -0.02f), new Vector3(0.66f, 0.08f, 0.72f), 0.006f);
					sketch.Box(materials.Enamel, new Vector3(x, 0.4f, -0.02f), new Vector3(0.7f, 0.66f, 0.78f), 0.015f);
					sketch.Box(materials.Enamel, new Vector3(x, 0.52f, 0.375f), new Vector3(0.62f, 0.36f, 0.025f), 0.008f);
					sketch.Box(materials.Enamel, new Vector3(x, 0.2f, 0.375f), new Vector3(0.62f, 0.2f, 0.025f), 0.008f);
					sketch.Box(materials.Brass, new Vector3(x, 0.63f, 0.4f), new Vector3(0.16f, 0.02f, 0.03f), 0.005f);

					for (int slot = 0; slot < 4; slot++)
					{
						sketch.Box(materials.Panel, new Vector3(x, 0.14f + slot * 0.04f, 0.388f), new Vector3(0.44f, 0.014f, 0.008f), 0.002f);
					}
				}

				sketch.Box(materials.Enamel, new Vector3(0f, 0.45f, -0.36f), new Vector3(0.94f, 0.56f, 0.04f), 0.006f);

				for (int index = 0; index < 4; index++)
				{
					float z = -0.335f + index * 0.2225f;
					sketch.Plank(station.Materials.Planks, new Vector3(-1.2f, DeskTop - 0.03f, z), new Vector3(1.2f, DeskTop - 0.03f, z), Vector3.forward, 0.22f, 0.06f);
				}

				sketch.Prism(materials.Enamel, new[]
				{
					new Vector2(SlopeFront, DeskTop), new Vector2(SlopeBack, HousingTop), new Vector2(HousingBack, HousingTop), new Vector2(HousingBack, DeskTop)
				}, -1.15f, 1.15f);
				sketch.Box(materials.Panel, new Vector3(0f, HousingTop, (SlopeBack + HousingBack) * 0.5f), new Vector3(2.34f, 0.025f, 0.35f), 0.008f);
				DrawCradle(sketch, materials, new Vector3(0f, HousingTop + 0.0125f, CradleZ));
				sketch.Box(materials.Panel, new Vector3(0.85f, DeskTop + 0.006f, 0.3f), new Vector3(0.34f, 0.012f, 0.16f), 0.003f);
			});

			Vector3 seat = new Vector3(0f, HousingTop + 0.0325f, CradleZ);
			BuildConsolePanel(station, materials, new Vector3(0f, (DeskTop + HousingTop) * 0.5f, (SlopeFront + SlopeBack) * 0.5f),
				-Mathf.Atan2(SlopeFront - SlopeBack, HousingTop - DeskTop) * Mathf.Rad2Deg);

			Transform fixedBolts = station.Part("Bolts_Fixed", sketch =>
			{
				foreach (float x in new[] { -BoltOffsetX, BoltOffsetX })
				{
					foreach (float z in new[] { -BoltOffsetZ, BoltOffsetZ })
					{
						DrawBolt(sketch, materials.Brass, seat + new Vector3(x, FlangeHeight, z), Vector3.up);
					}
				}
			});
			fixedBolts.gameObject.SetActive(false);
			station.Part("Bolts_Loose", sketch =>
			{
				for (int index = 0; index < 4; index++)
				{
					DrawBolt(sketch, materials.Brass, new Vector3(0.74f + index * 0.035f, DeskTop + 0.034f, 0.27f), Vector3.up);
				}
			});
			station.Part("Wrench", station.Model, new Vector3(0.86f, DeskTop + 0.018f, 0.335f), sketch =>
			{
				Vector3 center = new Vector3(0.86f, DeskTop + 0.012f, 0.335f);
				sketch.Box(materials.Steel, center + new Vector3(0f, 0.005f, 0f), new Vector3(0.17f, 0.009f, 0.016f), 0.002f);
				sketch.Ring(materials.Steel, center + new Vector3(0.1f, 0f, 0f), Vector3.up, 0.009f, 0.02f, 0.012f, 6);
				sketch.Ring(materials.Steel, center + new Vector3(-0.1f, 0f, 0f), Vector3.up, 0.007f, 0.017f, 0.012f, 6);
			});

			station.Block(new Vector3(0f, DeskTop * 0.5f, 0f), new Vector3(2.4f, DeskTop, 0.89f));
			station.Block(new Vector3(0f, (DeskTop + HousingTop) * 0.5f, -0.2f), new Vector3(2.3f, HousingTop - DeskTop, 0.46f));
			station.Anchor("approach", new Vector3(0f, 0f, 0.85f), FacingBack);
			station.Anchor("fork_socket", seat, 0f);
			station.Anchor("wrench", new Vector3(0.86f, DeskTop + 0.02f, 0.335f), 0f);
		}

		private static void BuildConsolePanel(CampAssembly station, StationMaterials materials, Vector3 center, float tilt)
		{
			const float Face = 0.012f;
			const float ScreenRadius = 0.165f;
			const float WaveHalfWidth = 0.15f;
			const float WaveOffset = 0.05f;
			const int WavePoints = 61;
			Vector3 switchCenter = center + new Vector3(0.85f, 0f, Face);
			Vector3 gaugeCenter = center + new Vector3(0.45f, 0.03f, Face);
			Vector3 screenCenter = center + new Vector3(0f, 0f, Face);

			Transform panel = station.Part("Panel", station.Model, center, sketch =>
			{
				sketch.Box(materials.Panel, center + Vector3.forward * (Face * 0.5f), new Vector3(2.2f, 0.47f, Face), 0.004f);
				sketch.Ring(materials.Brass, screenCenter, Vector3.forward, ScreenRadius, ScreenRadius + 0.03f, 0.025f, 48);
				sketch.Drum(materials.Screen, screenCenter, screenCenter + Vector3.forward * 0.004f, ScreenRadius, 0.001f, 48);
				sketch.Ring(materials.Brass, gaugeCenter, Vector3.forward, 0.08f, 0.095f, 0.02f);
				sketch.Drum(materials.Ivory, gaugeCenter, gaugeCenter + Vector3.forward * 0.004f, 0.08f, 0.001f, 32);
				DrawTicks(sketch, materials.Rubber, gaugeCenter + Vector3.forward * 0.005f, 0.064f, 60f, 7);

				for (int slot = 0; slot < 4; slot++)
				{
					sketch.Box(materials.Rubber, gaugeCenter + new Vector3(0f, -0.13f - slot * 0.022f, 0.001f), new Vector3(0.18f, 0.009f, 0.004f), 0.001f);
				}

				DrawSwitchBase(sketch, materials, switchCenter);

				for (int index = 0; index < 3; index++)
				{
					Vector3 knob = KnobCenter(center, index, Face);
					DrawTicks(sketch, materials.Ivory, knob + Vector3.forward * 0.001f, 0.088f, 135f, 11);
					DrawNumeral(sketch, materials.Ivory, knob + new Vector3(0f, -0.115f, 0.002f), 0.03f, index + 1);
					sketch.Ring(materials.Brass, knob + new Vector3(0f, 0.17f, 0f), Vector3.forward, 0.017f, 0.025f, 0.012f, 20);
					sketch.Lathe(WaveMaterial(materials, index), knob + new Vector3(0f, 0.17f, 0f), Vector3.forward,
						new[] { new Vector2(0.017f, 0f), new Vector2(0.017f, 0.012f), new Vector2(0.012f, 0.02f), new Vector2(0f, 0.023f) }, 16);
				}
			});

			for (int index = 0; index < 3; index++)
			{
				Material color = WaveMaterial(materials, index);
				Vector3 knob = KnobCenter(center, index, Face);
				station.Part("Knob_" + (index + 1), panel, knob, sketch =>
				{
					sketch.Drum(materials.Rubber, knob, knob + Vector3.forward * 0.016f, 0.066f, 0.004f, 32);
					sketch.Drum(materials.Rubber, knob + Vector3.forward * 0.016f, knob + Vector3.forward * 0.05f, 0.05f, 0.006f, 12);
					sketch.Drum(materials.Brass, knob + Vector3.forward * 0.05f, knob + Vector3.forward * 0.053f, 0.036f, 0.001f, 24);
					sketch.Box(color, knob + new Vector3(0f, 0.032f, 0.052f), new Vector3(0.008f, 0.032f, 0.006f), 0.001f);
				});

				Vector3 wave = screenCenter + new Vector3(0f, (1 - index) * WaveOffset, 0.008f);
				station.Part("Wave_" + (index + 1), panel, wave, sketch =>
				{
					Vector3[] path = new Vector3[WavePoints];
					float[] radii = new float[WavePoints];

					for (int point = 0; point < WavePoints; point++)
					{
						float share = point / (WavePoints - 1f) * 2f - 1f;
						float height = 0.042f * Mathf.Sin(share * Mathf.PI * 3f) * Mathf.Cos(share * Mathf.PI * 0.5f);
						path[point] = wave + new Vector3(share * WaveHalfWidth, height, 0f);
						radii[point] = 0.003f;
					}

					sketch.Tube(color, color, path, radii, 6);
				});
			}

			station.Part("Gauge_Needle", panel, gaugeCenter + new Vector3(0f, -0.03f, 0.009f), sketch =>
			{
				Vector3 pivot = gaugeCenter + new Vector3(0f, -0.03f, 0.009f);
				sketch.Box(materials.Red, pivot + new Vector3(0f, 0.04f, 0f), new Vector3(0.005f, 0.085f, 0.003f), 0.001f);
				sketch.Drum(materials.Rubber, pivot - Vector3.forward * 0.004f, pivot + Vector3.forward * 0.005f, 0.01f, 0.001f, 16);
			}).localRotation = Quaternion.Euler(0f, 0f, 48f);

			Vector3 hinge = AddSwitchLever(station, materials, "Switch_Lever", panel, switchCenter);
			panel.localRotation = Quaternion.Euler(tilt, 0f, 0f);

			for (int index = 0; index < 3; index++)
			{
				station.Anchor("knob_" + (index + 1), panel.TransformPoint(KnobCenter(Vector3.zero, index, Face + 0.05f)), FacingBack);
			}

			station.Anchor("switch", panel.TransformPoint(hinge - center + new Vector3(0f, 0.2f, 0.06f)), FacingBack);
		}

		public static void BuildTapeRecorder(CampAssembly station)
		{
			const float Front = 0.085f;
			const float ReelX = 0.1f;
			const float ReelY = 0.29f;
			StationMaterials materials = new StationMaterials();

			station.Part("Body", sketch =>
			{
				sketch.Box(materials.Enamel, new Vector3(0f, 0.215f, -0.015f), new Vector3(0.4f, 0.39f, 0.19f), 0.006f);
				sketch.Box(materials.Panel, new Vector3(0f, 0.255f, Front - 0.007f), new Vector3(0.385f, 0.295f, 0.012f), 0.003f);

				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Plank(station.Materials.Planks, new Vector3(side * 0.211f, 0.015f, -0.01f), new Vector3(side * 0.211f, 0.415f, -0.01f), Vector3.forward, 0.21f, 0.024f);
					sketch.Drum(materials.Brass, new Vector3(side * 0.13f, 0.41f, -0.015f), new Vector3(side * 0.13f, 0.44f, -0.015f), 0.009f, 0.002f, 14);
					sketch.Drum(materials.Steel, new Vector3(side * 0.135f, 0.185f, Front - 0.002f), new Vector3(side * 0.135f, 0.185f, Front + 0.024f), 0.009f, 0.002f, 16);
					sketch.Box(materials.Rubber, new Vector3(side * 0.15f, 0.01f, 0.04f), new Vector3(0.05f, 0.02f, 0.05f), 0.003f);
					sketch.Box(materials.Rubber, new Vector3(side * 0.15f, 0.01f, -0.07f), new Vector3(0.05f, 0.02f, 0.05f), 0.003f);
				}

				sketch.Box(materials.Rubber, new Vector3(0f, 0.441f, -0.015f), new Vector3(0.3f, 0.018f, 0.03f), 0.006f);
				sketch.Box(materials.Steel, new Vector3(0f, 0.162f, Front + 0.01f), new Vector3(0.12f, 0.04f, 0.026f), 0.004f);

				for (int slot = 0; slot < 5; slot++)
				{
					sketch.Box(materials.Rubber, new Vector3(-0.13f, 0.045f + slot * 0.014f, 0.08f), new Vector3(0.09f, 0.006f, 0.004f), 0.001f);
				}
			});

			for (int side = 0; side < 2; side++)
			{
				string name = side == 0 ? "Left" : "Right";
				Vector3 center = new Vector3(side == 0 ? ReelX : -ReelX, ReelY, Front);
				station.Part("Reel_" + name, station.Model, center, sketch => DrawReel(sketch, materials, center));
				Transform pack = station.Part("Tape_" + name, station.Model, center + Vector3.forward * 0.006f, sketch =>
					sketch.Ring(materials.Tape, center + Vector3.forward * 0.006f, Vector3.forward, 0.022f, 0.078f, 0.012f, 40));
				pack.localScale = side == 0 ? Vector3.one : new Vector3(0.42f, 0.42f, 1f);
			}

			station.Part("Tape_Path", sketch =>
			{
				Vector3[] points =
				{
					new Vector3(-0.133f, ReelY, Front + 0.012f), new Vector3(-0.1445f, 0.185f, Front + 0.012f), new Vector3(-0.135f, 0.1755f, Front + 0.012f),
					new Vector3(-0.06f, 0.1405f, Front + 0.012f), new Vector3(0.06f, 0.1405f, Front + 0.012f), new Vector3(0.135f, 0.1755f, Front + 0.012f),
					new Vector3(0.1445f, 0.185f, Front + 0.012f), new Vector3(0.178f, ReelY, Front + 0.012f)
				};

				for (int index = 0; index < points.Length - 1; index++)
				{
					Vector3 step = points[index + 1] - points[index];
					sketch.Box(materials.Tape, (points[index] + points[index + 1]) * 0.5f, new Vector3(step.magnitude + 0.001f, 0.0012f, 0.01f), 0.0003f,
						Quaternion.Euler(0f, 0f, Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg));
				}
			});

			for (int index = 0; index < 5; index++)
			{
				Vector3 center = new Vector3(0.15f - index * 0.043f, 0.066f, Front + 0.004f);
				Material color = index == 4 ? materials.Red : materials.Ivory;
				station.Part("Key_" + (index + 1), station.Model, center, sketch => sketch.Box(color, center, new Vector3(0.036f, 0.055f, 0.03f), 0.005f));
			}

			station.Block(new Vector3(0f, 0.225f, 0f), new Vector3(0.45f, 0.45f, 0.24f));
			station.Anchor("approach", new Vector3(0f, 0f, 0.7f), FacingBack);
			station.Anchor("keys", new Vector3(0.06f, 0.066f, 0.11f), FacingBack);
			station.Anchor("reel_left", new Vector3(ReelX, ReelY, 0.11f), FacingBack);
			station.Anchor("reel_right", new Vector3(-ReelX, ReelY, 0.11f), FacingBack);
		}

		public static void BuildGenerator(CampAssembly station)
		{
			const float AxisY = 0.4f;
			const float WheelX = 0.5f;
			StationMaterials materials = new StationMaterials();

			station.Part("Engine", sketch =>
			{
				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Box(materials.Panel, new Vector3(0f, 0.05f, side * 0.24f), new Vector3(1.36f, 0.1f, 0.08f), 0.01f);
					sketch.Box(materials.Panel, new Vector3(side * 0.42f, 0.075f, 0f), new Vector3(0.1f, 0.05f, 0.42f), 0.008f);
					sketch.Box(materials.Panel, new Vector3(-0.4f, 0.15f, side * 0.13f), new Vector3(0.3f, 0.12f, 0.05f), 0.008f);
				}

				sketch.Box(materials.Enamel, new Vector3(0.14f, 0.29f, 0f), new Vector3(0.4f, 0.4f, 0.36f), 0.03f);
				sketch.Box(materials.Panel, new Vector3(0.14f, 0.11f, 0f), new Vector3(0.44f, 0.06f, 0.4f), 0.01f);

				for (int fin = 0; fin < 5; fin++)
				{
					sketch.Box(materials.Steel, new Vector3(0.14f, 0.51f + fin * 0.032f, 0f), new Vector3(0.28f, 0.014f, 0.28f), 0.004f);
				}

				sketch.Box(materials.Steel, new Vector3(0.14f, 0.57f, 0f), new Vector3(0.21f, 0.2f, 0.21f), 0.01f);
				sketch.Box(materials.Enamel, new Vector3(0.14f, 0.685f, 0f), new Vector3(0.24f, 0.05f, 0.24f), 0.012f);
				sketch.Drum(materials.Brass, new Vector3(0.14f, 0.7f, 0.06f), new Vector3(0.14f, 0.75f, 0.06f), 0.016f, 0.003f, 6);
				sketch.Drum(materials.Enamel, new Vector3(-0.66f, AxisY, 0f), new Vector3(-0.12f, AxisY, 0f), 0.2f, 0.03f, 32);

				foreach (float x in new[] { -0.6f, -0.24f })
				{
					sketch.Ring(materials.Panel, new Vector3(x, AxisY, 0f), Vector3.right, 0.19f, 0.21f, 0.03f);
				}

				sketch.Drum(materials.Steel, new Vector3(-0.13f, AxisY, 0f), new Vector3(WheelX - 0.03f, AxisY, 0f), 0.035f, 0.003f, 18);
				sketch.Box(materials.Panel, new Vector3(-0.42f, AxisY, 0.2f), new Vector3(0.2f, 0.16f, 0.07f), 0.01f);
				sketch.Ring(materials.Brass, new Vector3(-0.42f, AxisY + 0.02f, 0.235f), Vector3.forward, 0.036f, 0.045f, 0.01f, 24);
				sketch.Drum(materials.Ivory, new Vector3(-0.42f, AxisY + 0.02f, 0.235f), new Vector3(-0.42f, AxisY + 0.02f, 0.239f), 0.036f, 0.001f, 24);
				sketch.Box(materials.Red, new Vector3(-0.428f, AxisY + 0.03f, 0.241f), new Vector3(0.004f, 0.034f, 0.003f), 0.001f, Quaternion.Euler(0f, 0f, 35f));
			});

			station.Part("Tank", sketch =>
			{
				Vector3 from = new Vector3(-0.62f, 0.83f, 0f);
				Vector3 to = new Vector3(-0.1f, 0.83f, 0f);
				sketch.Drum(materials.Red, from, to, 0.125f, 0.04f, 32);

				foreach (float x in new[] { -0.52f, -0.2f })
				{
					sketch.Ring(materials.Steel, new Vector3(x - 0.012f, 0.83f, 0f), Vector3.right, 0.12f, 0.13f, 0.024f);
					sketch.Box(materials.Panel, new Vector3(x, 0.655f, 0f), new Vector3(0.04f, 0.15f, 0.16f), 0.006f);
				}

				sketch.Drum(materials.Brass, new Vector3(-0.36f, 0.945f, 0f), new Vector3(-0.36f, 0.99f, 0f), 0.034f, 0.006f, 12);
				DrawTube(sketch, materials.Brass, 0.008f, new Vector3(-0.14f, 0.74f, 0.06f), new Vector3(-0.12f, 0.6f, 0.1f), new Vector3(-0.04f, 0.58f, 0.1f), new Vector3(0.05f, 0.58f, 0.09f));
			});

			station.Part("Exhaust", sketch =>
			{
				DrawTube(sketch, materials.Steel, 0.024f, new Vector3(0.14f, 0.6f, -0.09f), new Vector3(0.14f, 0.6f, -0.26f), new Vector3(0.14f, 0.62f, -0.225f), new Vector3(0.14f, 0.76f, -0.225f));
				sketch.Drum(materials.Panel, new Vector3(0.14f, 0.73f, -0.225f), new Vector3(0.14f, 0.92f, -0.225f), 0.05f, 0.015f, 24);
				sketch.Ring(materials.Steel, new Vector3(0.14f, 0.91f, -0.225f), Vector3.up, 0.018f, 0.025f, 0.09f, 18);
			});

			Vector3 wheel = new Vector3(WheelX, AxisY, 0f);
			station.Part("Flywheel", station.Model, wheel, sketch =>
			{
				sketch.Ring(materials.Panel, wheel - Vector3.right * 0.035f, Vector3.right, 0.215f, 0.28f, 0.07f, 48);
				sketch.Drum(materials.Panel, wheel - Vector3.right * 0.045f, wheel + Vector3.right * 0.05f, 0.06f, 0.008f, 24);

				for (int spoke = 0; spoke < 5; spoke++)
				{
					Quaternion turn = Quaternion.Euler(spoke * 72f, 0f, 0f);
					sketch.Box(materials.Panel, wheel + turn * new Vector3(0f, 0.135f, 0f), new Vector3(0.026f, 0.18f, 0.042f), 0.006f, turn);
				}

				sketch.Drum(materials.Steel, wheel + Vector3.right * 0.045f, wheel + Vector3.right * 0.1f, 0.022f, 0.003f, 16);
				sketch.Box(materials.Steel, wheel + new Vector3(0.09f, 0.075f, 0f), new Vector3(0.018f, 0.2f, 0.036f), 0.005f);
				sketch.Drum(materials.Red, wheel + new Vector3(0.095f, 0.155f, 0f), wheel + new Vector3(0.2f, 0.155f, 0f), 0.017f, 0.005f, 16);
			});

			Vector3 plug = new Vector3(-0.62f, 0.03f, 0.55f);
			station.Part("Cable_Loose", sketch =>
			{
				DrawTube(sketch, materials.Rubber, 0.014f, new Vector3(-0.42f, 0.34f, 0.23f), new Vector3(-0.42f, 0.02f, 0.4f), new Vector3(-0.3f, 0.016f, plug.z), plug);
				DrawPlug(sketch, materials, plug);
			});
			Vector3 plugged = new Vector3(-1.05f, 0.45f, 0f);
			station.Part("Cable_Plugged", sketch =>
			{
				DrawTube(sketch, materials.Rubber, 0.014f, new Vector3(-0.42f, 0.34f, 0.23f), new Vector3(-0.5f, 0.02f, 0.5f), new Vector3(-0.86f, 0.45f, 0f), plugged);
				DrawPlug(sketch, materials, plugged);
			}).gameObject.SetActive(false);

			station.Block(new Vector3(-0.02f, 0.36f, 0f), new Vector3(1.4f, 0.72f, 0.56f));
			station.Block(new Vector3(-0.3f, 0.86f, 0f), new Vector3(0.7f, 0.28f, 0.28f));
			station.Anchor("approach", new Vector3(0f, 0f, 0.9f), FacingBack);
			station.Anchor("crank", new Vector3(1.05f, 0f, 0f), -90f);
			station.Anchor("refuel", new Vector3(-0.36f, 0.99f, 0f), 0f);
			station.Anchor("switchboard_spot", new Vector3(plugged.x - PlugLength - 0.5f, 0f, 0f), 0f);
			station.Anchor("cable_end", plug - Vector3.right * 0.09f, -90f);
		}

		public static void BuildSwitchboard(CampAssembly station)
		{
			const float PanelY = 1.15f;
			const float PanelFront = 0.034f;
			const float PanelBottom = 0.79f;
			const float SwitchStep = 0.28f;
			const float SocketFace = 0.5f;
			const float SocketY = 0.45f;
			StationMaterials materials = new StationMaterials();

			station.Part("Board", sketch =>
			{
				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Box(materials.Panel, new Vector3(side * 0.42f, 0.8f, -0.055f), new Vector3(0.05f, 1.56f, 0.05f), 0.005f);
					sketch.Box(materials.Panel, new Vector3(side * 0.42f, 0.02f, 0f), new Vector3(0.09f, 0.04f, 0.4f), 0.006f);
				}

				sketch.Box(materials.Panel, new Vector3(0f, 0.3f, -0.045f), new Vector3(0.8f, 0.05f, 0.03f), 0.005f);
				sketch.Box(materials.Enamel, new Vector3(0f, PanelY, 0f), new Vector3(0.94f, 0.72f, 0.056f), 0.01f);
				sketch.Box(materials.Panel, new Vector3(0f, PanelY, 0.028f), new Vector3(0.88f, 0.66f, 0.012f), 0.003f);

				for (int index = 0; index < 3; index++)
				{
					Vector3 center = new Vector3((1 - index) * SwitchStep, PanelY, PanelFront);
					DrawSwitchBase(sketch, materials, center);
					DrawNumeral(sketch, materials.Ivory, center + new Vector3(0f, -0.25f, 0.002f), 0.05f, index + 1);
					sketch.Ring(materials.Brass, center + new Vector3(0f, 0.265f, 0f), Vector3.forward, 0.021f, 0.031f, 0.012f, 20);
					DrawLamp(sketch, materials.Ivory, center + new Vector3(0f, 0.265f, 0f), 0.021f);
					sketch.Drum(materials.Steel, new Vector3(center.x, 0f, -0.01f), new Vector3(center.x, PanelBottom + 0.01f, -0.01f), 0.016f, 0.001f, 14);
					sketch.Ring(materials.Brass, new Vector3(center.x, 0.285f, -0.01f), Vector3.up, 0.014f, 0.022f, 0.03f, 16);
				}

				Vector3 socket = new Vector3(SocketFace, SocketY, 0f);
				sketch.Box(materials.Panel, socket - Vector3.right * 0.045f, new Vector3(0.09f, 0.14f, 0.1f), 0.006f);
				sketch.Ring(materials.Ivory, socket - Vector3.right * 0.002f, Vector3.right, 0.032f, 0.044f, 0.012f, 24);

				foreach (float z in new[] { -PinOffset, PinOffset })
				{
					sketch.Drum(materials.Brass, socket + new Vector3(-0.002f, 0f, z), socket + new Vector3(0.002f, 0f, z), 0.008f, 0.0005f, 12);
				}

				sketch.Drum(materials.Steel, new Vector3(0.455f, SocketY + 0.06f, 0.015f), new Vector3(0.455f, PanelBottom + 0.01f, 0.015f), 0.014f, 0.001f, 14);
			});

			for (int index = 0; index < 3; index++)
			{
				Vector3 center = new Vector3((1 - index) * SwitchStep, PanelY, PanelFront);
				Vector3 hinge = AddSwitchLever(station, materials, "Switch_Lever_" + (index + 1), station.Model, center);
				Vector3 lamp = center + new Vector3(0f, 0.265f, 0f);
				Material color = WaveMaterial(materials, index);
				station.Part("Lamp_Lit_" + (index + 1), station.Model, lamp, sketch => DrawLamp(sketch, color, lamp, 0.0225f)).gameObject.SetActive(false);
				station.Anchor("switch_" + (index + 1), hinge + new Vector3(0f, 0.05f, 0.2f), FacingBack);
			}

			station.Block(new Vector3(0f, 0.79f, 0f), new Vector3(0.96f, 1.58f, 0.12f));
			station.Anchor("approach", new Vector3(0f, 0f, 0.7f), FacingBack);
			station.Anchor("socket", new Vector3(SocketFace, SocketY, 0f), 90f);
		}

		private static void DrawSwitchBase(CampMeshSketch sketch, StationMaterials materials, Vector3 switchCenter)
		{
			sketch.Box(materials.Ivory, switchCenter + Vector3.forward * 0.006f, new Vector3(0.24f, 0.4f, 0.012f), 0.004f);

			foreach (float x in new[] { -0.05f, 0.05f })
			{
				foreach (float y in new[] { -0.09f, 0.08f })
				{
					foreach (float side in new[] { -0.011f, 0.011f })
					{
						sketch.Box(materials.Brass, switchCenter + new Vector3(x + side, y, 0.028f), new Vector3(0.006f, 0.035f, 0.034f), 0.001f);
					}
				}
			}
		}

		private static Vector3 AddSwitchLever(CampAssembly station, StationMaterials materials, string name, Transform parent, Vector3 switchCenter)
		{
			Vector3 hinge = switchCenter + new Vector3(0f, -0.09f, 0.034f);
			station.Part(name, parent, hinge, sketch =>
			{
				foreach (float x in new[] { -0.05f, 0.05f })
				{
					sketch.Box(materials.Brass, hinge + new Vector3(x, 0.095f, 0f), new Vector3(0.012f, 0.21f, 0.022f), 0.002f);
				}

				sketch.Box(materials.Rubber, hinge + new Vector3(0f, 0.205f, 0f), new Vector3(0.14f, 0.026f, 0.03f), 0.004f);
				sketch.Drum(materials.Red, hinge + new Vector3(0f, 0.2f, 0.01f), hinge + new Vector3(0f, 0.2f, 0.105f), 0.016f, 0.006f, 18);
				sketch.Drum(materials.Brass, hinge + new Vector3(-0.07f, 0f, 0f), hinge + new Vector3(0.07f, 0f, 0f), 0.006f, 0.001f, 12);
			}).localRotation = Quaternion.Euler(75f, 0f, 0f);

			return hinge;
		}

		private static void DrawLamp(CampMeshSketch sketch, Material material, Vector3 center, float radius)
		{
			sketch.Lathe(material, center, Vector3.forward,
				new[] { new Vector2(radius, 0f), new Vector2(radius, 0.012f), new Vector2(radius * 0.7f, 0.021f), new Vector2(0f, 0.025f) }, 18);
		}

		private static void DrawPlug(CampMeshSketch sketch, StationMaterials materials, Vector3 plug)
		{
			sketch.Drum(materials.Ivory, plug + Vector3.right * 0.015f, plug - Vector3.right * PlugLength, 0.03f, 0.006f, 20);

			foreach (float z in new[] { -PinOffset, PinOffset })
			{
				sketch.Drum(materials.Brass, plug + new Vector3(-0.05f, 0f, z), plug + new Vector3(-0.09f, 0f, z), 0.005f, 0.001f, 10);
			}
		}

		private static Material WaveMaterial(StationMaterials materials, int index)
		{
			return index == 0 ? materials.WaveAmber : index == 1 ? materials.WaveMint : materials.WaveSky;
		}

		private static Vector3 KnobCenter(Vector3 center, int index, float depth)
		{
			return center + new Vector3(-0.4f - index * 0.25f, -0.03f, depth);
		}

		public static void DrawTicks(CampMeshSketch sketch, Material material, Vector3 center, float radius, float reach, int count)
		{
			for (int index = 0; index < count; index++)
			{
				Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Lerp(reach, -reach, index / (count - 1f)));
				float length = index % 2 == 0 ? 0.014f : 0.008f;
				sketch.Box(material, center + turn * Vector3.up * radius, new Vector3(0.0035f, length, 0.002f), 0.0004f, turn);
			}
		}

		private static void DrawNumeral(CampMeshSketch sketch, Material material, Vector3 center, float height, int number)
		{
			string text = Numerals[number - 1];
			float narrow = height * 0.32f;
			float wide = height * 0.8f;
			float width = 0f;

			foreach (char letter in text)
			{
				width += letter == 'V' ? wide : narrow;
			}

			float cursor = -width * 0.5f;

			for (int index = text.Length - 1; index >= 0; index--)
			{
				float advance = text[index] == 'V' ? wide : narrow;
				Vector3 middle = center + Vector3.right * (cursor + advance * 0.5f);
				cursor += advance;
				Vector3 stroke = new Vector3(height * 0.14f, height, height * 0.09f);

				if (text[index] == 'I')
				{
					sketch.Box(material, middle, stroke, height * 0.02f);

					continue;
				}

				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Box(material, middle + Vector3.right * (side * height * 0.16f), stroke, height * 0.02f, Quaternion.Euler(0f, 0f, -side * 18f));
				}
			}
		}

		private static void DrawBolt(CampMeshSketch sketch, Material material, Vector3 seat, Vector3 up)
		{
			sketch.Drum(material, seat, seat + up * 0.009f, 0.0105f, 0.0015f, 6);
			sketch.Drum(material, seat - up * 0.022f, seat, 0.005f, 0.0005f, 10);
		}

		private static void DrawCradle(CampMeshSketch sketch, StationMaterials materials, Vector3 center)
		{
			sketch.Box(materials.Brass, center + Vector3.up * 0.01f, new Vector3(0.24f, 0.02f, 0.17f), 0.004f);

			foreach (float side in new[] { -1f, 1f })
			{
				sketch.Box(materials.Brass, center + new Vector3(side * 0.0865f, 0.027f, 0f), new Vector3(0.018f, 0.018f, 0.12f), 0.003f);
				sketch.Box(materials.Brass, center + new Vector3(0f, 0.027f, side * 0.0515f), new Vector3(0.155f, 0.018f, 0.018f), 0.003f);

				foreach (float z in new[] { -BoltOffsetZ, BoltOffsetZ })
				{
					sketch.Drum(materials.Rubber, center + new Vector3(side * BoltOffsetX, 0.015f, z), center + new Vector3(side * BoltOffsetX, 0.0204f, z), 0.0065f, 0.0001f, 14);
				}
			}
		}

		private static void DrawReel(CampMeshSketch sketch, StationMaterials materials, Vector3 center)
		{
			foreach (float depth in new[] { 0.002f, 0.02f })
			{
				Vector3 plate = center + Vector3.forward * depth;
				sketch.Ring(materials.Steel, plate, Vector3.forward, 0.08f, 0.092f, 0.003f, 40);
				sketch.Ring(materials.Steel, plate, Vector3.forward, 0.008f, 0.03f, 0.003f, 24);

				for (int spoke = 0; spoke < 3; spoke++)
				{
					Quaternion turn = Quaternion.Euler(0f, 0f, spoke * 120f);
					sketch.Box(materials.Steel, plate + turn * new Vector3(0f, 0.055f, 0.0015f), new Vector3(0.026f, 0.056f, 0.003f), 0.0008f, turn);
				}
			}

			sketch.Drum(materials.Ivory, center, center + Vector3.forward * 0.02f, 0.021f, 0.001f, 24);
			sketch.Drum(materials.Brass, center + Vector3.forward * 0.02f, center + Vector3.forward * 0.032f, 0.009f, 0.002f, 6);
		}

		private static void DrawTube(CampMeshSketch sketch, Material material, float radius, Vector3 from, Vector3 fromHandle, Vector3 toHandle, Vector3 to)
		{
			const int Steps = 18;
			Vector3[] path = new Vector3[Steps + 1];
			float[] radii = new float[Steps + 1];

			for (int index = 0; index <= Steps; index++)
			{
				float share = index / (float)Steps;
				float rest = 1f - share;
				path[index] = rest * rest * rest * from + 3f * rest * rest * share * fromHandle + 3f * rest * share * share * toHandle + share * share * share * to;
				radii[index] = radius;
			}

			sketch.Tube(material, material, path, radii, 12);
		}
	}
}
