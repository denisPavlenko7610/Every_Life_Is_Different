using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal static class SeaplaneItems
	{
		private const float FacingBack = 180f;
		private const float SkinThickness = 0.035f;
		private const float FloorY = 1.36f;
		private const float NoseZ = 3.75f;
		private const float SplitZ = -2.75f;
		private const float TailZ = -5.95f;
		private const float CockpitZ = 1.95f;
		private const float RearWallZ = -2.5f;
		private const float DoorBack = -2.32f;
		private const float DoorFront = -1.6f;
		private const float DoorBottomY = 1.4f;
		private const float DoorTopY = 3.02f;
		private const float WindowLowY = 2.14f;
		private const float WindowHighY = 2.72f;
		private const float WindowHalf = 0.22f;
		private const float WingSpan = 8.5f;
		private const float FloatX = 1.35f;
		private const float EngineY = 1.95f;
		private const float PropellerZ = 5.5f;
		private const float SeatX = 0.47f;
		private const float PilotZ = 2.78f;
		private const float DashZ = 3.2f;
		private const float DashY = 2.2f;
		private const int RowCount = 4;

		private static readonly HullLoft Hull = new HullLoft(
			new[] { TailZ, -5f, -3.6f, -2.5f, 2f, 2.35f, 3.4f, NoseZ },
			new[] { 0.03f, 0.36f, 0.76f, 0.95f, 0.95f, 0.93f, 0.68f, 0.6f },
			new[] { 2.5f, 2.02f, 1.45f, 1.15f, 1.15f, 1.17f, 1.3f, 1.36f },
			new[] { 2.56f, 2.86f, 3.17f, 3.32f, 3.32f, 3.3f, 2.6f, 2.54f },
			new[] { 2f, 2.2f, 2.6f, 3f, 3f, 2.8f, 2.1f, 2f });

		private static readonly HullLoft Cowl = new HullLoft(
			new[] { 3.7f, 4.3f, 5f, 5.3f, 5.4f },
			new[] { 0.61f, 0.67f, 0.67f, 0.62f, 0.55f },
			new[] { EngineY - 0.61f, EngineY - 0.67f, EngineY - 0.67f, EngineY - 0.62f, EngineY - 0.55f },
			new[] { EngineY + 0.61f, EngineY + 0.67f, EngineY + 0.67f, EngineY + 0.62f, EngineY + 0.55f },
			new[] { 2f, 2f, 2f, 2f, 2f });

		public static void BuildSeaplane(CampAssembly plane)
		{
			SeaplaneMaterials materials = new SeaplaneMaterials();
			AddHull(plane, materials, null);
			AddTail(plane, materials, false);
			AddWing(plane, materials, plane.Model, "Wing_Left", -1f, 0f, WingSpan, false, false);
			AddWing(plane, materials, plane.Model, "Wing_Right", 1f, 0f, WingSpan, false, false);
			AddFloat(plane, materials, "Float_Left", -1f);
			AddFloat(plane, materials, "Float_Right", 1f);
			plane.Part("Float_Bars", sketch =>
			{
				foreach (float z in new[] { 2.1f, -1.2f })
				{
					sketch.Drum(materials.Details.Steel, new Vector3(-FloatX, 0.8f, z), new Vector3(FloatX, 0.8f, z), 0.035f, 0.004f, 14);
				}
			});
			plane.Part("Ladder", sketch =>
			{
				float middle = (DoorBack + DoorFront) * 0.5f;

				foreach (float z in new[] { middle - 0.2f, middle + 0.2f })
				{
					sketch.Drum(materials.Details.Steel, new Vector3(-1.2f, 0.8f, z), new Vector3(-0.8f, DoorBottomY, z), 0.02f, 0.003f, 12);
				}

				for (int step = 0; step < 2; step++)
				{
					Vector3 center = Vector3.Lerp(new Vector3(-1.2f, 0.8f, middle), new Vector3(-0.8f, DoorBottomY, middle), 0.36f + step * 0.34f);
					sketch.Box(materials.Details.Steel, center, new Vector3(0.13f, 0.025f, 0.42f), 0.005f);
				}
			});

			Light light = new GameObject("Glow").AddComponent<Light>();
			light.transform.SetParent(plane.Model.Find("Hull/Cabin_Light"), false);
			light.transform.position = new Vector3(0f, 2.9f, 0f);
			light.type = LightType.Point;
			light.color = new Color(1f, 0.9f, 0.72f);
			light.intensity = 1f;
			light.range = 3.5f;
			light.shadows = LightShadows.None;
			plane.Anchor("approach", new Vector3(-2.4f, 0f, (DoorBack + DoorFront) * 0.5f), 90f);
			plane.Anchor("float_step", new Vector3(-FloatX, 0.86f, (DoorBack + DoorFront) * 0.5f), 90f);
		}

		public static void BuildWreck(CampAssembly wreck)
		{
			SeaplaneMaterials materials = new SeaplaneMaterials();
			Vector3 hole = new Vector3(0.75f, 128f, 0f);
			Transform hull = AddHull(wreck, materials, hole);
			AddWing(wreck, materials, hull, "Wing_Right", 1f, 0f, WingSpan, false, false);
			AddWing(wreck, materials, hull, "Wing_Left_Stub", -1f, 0f, 1.7f, false, true);
			wreck.Settle(hull, 0, 0, new Vector3(0f, 2.2f, 0f), Vector3.zero, Quaternion.Euler(3f, 0f, -5f));

			int anchors = wreck.AnchorCount;
			int colliders = wreck.ColliderCount;
			Transform tail = AddTail(wreck, materials, true);
			wreck.Settle(tail, anchors, colliders, new Vector3(0f, 2.3f, -4.3f), new Vector3(1.5f, 0f, -7.4f), Quaternion.Euler(-4f, 32f, 24f));

			anchors = wreck.AnchorCount;
			colliders = wreck.ColliderCount;
			Transform wing = AddWing(wreck, materials, wreck.Model, "Wing_Left_Torn", -1f, 2f, WingSpan, true, false);
			wreck.Settle(wing, anchors, colliders, new Vector3(-5f, 3.5f, 1.2f), new Vector3(-6.2f, 0f, 1.6f), Quaternion.Euler(4f, -38f, -3f));

			anchors = wreck.AnchorCount;
			colliders = wreck.ColliderCount;
			Transform ashore = AddFloat(wreck, materials, "Float_Ashore", -1f);
			wreck.Settle(ashore, anchors, colliders, new Vector3(-FloatX, 0.4f, 0.4f), new Vector3(-5.4f, 0f, -5.4f), Quaternion.Euler(0f, 64f, 14f));

			Vector3 foot = new Vector3(-1.75f, 0.09f, -3.1f);
			Vector3 head = new Vector3(-1.02f, 1.75f, -0.9f);
			wreck.Part("Beam", wreck.Model, foot, sketch =>
			{
				Vector3 along = (head - foot).normalized;
				Vector3 outward = Vector3.ProjectOnPlane(Vector3.left, along).normalized;
				sketch.Plank(materials.Details.Steel, foot, head, outward, 0.12f, 0.02f);

				foreach (float side in new[] { -0.06f, 0.06f })
				{
					sketch.Plank(materials.Details.Steel, foot + outward * side, head + outward * side, Vector3.Cross(along, outward), 0.11f, 0.018f);
				}
			});
			wreck.Anchor("beam_grip_low", Vector3.Lerp(foot, head, 0.3f), 90f);
			wreck.Anchor("beam_grip_high", Vector3.Lerp(foot, head, 0.6f), 90f);
			wreck.Anchor("approach", new Vector3(-2.7f, 0f, -1.9f), 90f);
		}

		private static Transform AddHull(CampAssembly plane, SeaplaneMaterials materials, Vector3? hole)
		{
			bool isWreck = hole.HasValue;
			Transform hull = plane.Part("Hull");
			List<Opening> windows = Windows(isWreck ? 0 : -1);
			Opening door = DoorOpening();
			List<Opening> cuts = new List<Opening>(windows) { door };

			if (isWreck)
			{
				cuts.AddRange(BrokenWindows());
				cuts.Add(HoleOpening(hole.Value));
			}

			float[] rows = Rows(SplitZ, NoseZ, 0.15f, cuts);
			float[] angles = Angles(cuts);

			plane.Part("Fuselage", hull, Vector3.zero, sketch =>
			{
				sketch.Shell(Hull.Point, Hull.Center, (z, angle) => WarpHull(z, angle, hole, 1f), rows, angles,
					(z, angle) => !IsInside(cuts, z, angle), (z, angle) => Livery(materials, angle), materials.Interior, SkinThickness);
				DrawFrames(sketch, materials.Details.Steel, windows);
				DrawFrames(sketch, materials.Details.Rubber, new List<Opening> { door });

				if (!isWreck)
				{
					DrawHoop(sketch, materials.Coral, SplitZ);
				}

				sketch.Box(materials.Cream, new Vector3(0f, 3.36f, 1.25f), new Vector3(1.25f, 0.12f, 2.1f), 0.05f);
			});

			plane.Part("Cabin", hull, Vector3.zero, sketch => DrawCabin(sketch, materials));
			plane.Part("Glass", hull, Vector3.zero, sketch => sketch.Shell(Hull.Point, Hull.Center, null, rows, angles,
				(z, angle) => IsInside(windows, z, angle), (z, angle) => materials.Glass, materials.Glass, 0.012f));
			plane.Part("Seats", hull, Vector3.zero, sketch =>
			{
				for (int row = 0; row < RowCount; row++)
				{
					foreach (float side in new[] { -1f, 1f })
					{
						DrawSeat(sketch, materials, new Vector3(side * SeatX, FloorY, SeatZ(row)));
					}
				}

				DrawSeat(sketch, materials, new Vector3(-0.43f, FloorY, PilotZ));
				DrawSeat(sketch, materials, new Vector3(0.43f, FloorY, PilotZ));
			});
			AddDoors(plane, materials, hull, door);
			AddDashboard(plane, materials, hull);
			AddEngine(plane, materials, hull);
			plane.Part("Cabin_Light", hull, Vector3.zero, sketch =>
			{
				Material color = isWreck ? materials.Details.Ivory : materials.Light;

				foreach (float z in new[] { 1.2f, 0f, -1.2f })
				{
					sketch.Box(color, new Vector3(0f, 3.265f, z), new Vector3(0.14f, 0.03f, 0.5f), 0.008f);
				}
			});
			AddHullAnchors(plane);
			AddHullColliders(plane);

			return hull;
		}

		private static void DrawCabin(CampMeshSketch sketch, SeaplaneMaterials materials)
		{
			const float DoorwayHalf = 0.31f;
			const float DoorwayTop = 3.06f;
			sketch.Cloth(materials.Floor, (u, v) =>
			{
				float z = Mathf.Lerp(RearWallZ, 3.45f, v);

				return new Vector3(Mathf.Lerp(-1f, 1f, u) * (Hull.HalfWidthAt(z, FloorY - 0.02f) - 0.02f), FloorY - 0.02f, z);
			}, 1, 34, 0.04f, false);
			DrawWall(sketch, materials.Interior, RearWallZ, FloorY, Hull.TopAt(RearWallZ) - 0.03f, (y, side) => side);
			DrawWall(sketch, materials.Interior, 3.45f, 1.36f, Hull.TopAt(3.45f) - 0.03f, (y, side) => side);

			foreach (float side in new[] { -1f, 1f })
			{
				sketch.Cloth(materials.Interior, (u, v) =>
				{
					float y = Mathf.Lerp(FloorY, 3.27f, v);

					return new Vector3(side * Mathf.Lerp(DoorwayHalf, Mathf.Max(DoorwayHalf, Hull.HalfWidthAt(CockpitZ, y) - 0.015f), u), y, CockpitZ);
				}, 1, 16, 0.03f, false);
				sketch.Box(materials.Details.Steel, new Vector3(side * DoorwayHalf, (FloorY + DoorwayTop) * 0.5f, CockpitZ), new Vector3(0.03f, DoorwayTop - FloorY, 0.05f), 0.005f);
			}

			sketch.Box(materials.Interior, new Vector3(0f, (DoorwayTop + 3.29f) * 0.5f, CockpitZ), new Vector3(DoorwayHalf * 2f, 3.29f - DoorwayTop, 0.03f), 0.004f);
			sketch.Box(materials.Details.Steel, new Vector3(0f, DoorwayTop, CockpitZ), new Vector3(DoorwayHalf * 2f + 0.03f, 0.03f, 0.05f), 0.005f);
		}

		private static void DrawWall(CampMeshSketch sketch, Material material, float z, float fromY, float toY, Func<float, float, float> reach)
		{
			sketch.Cloth(material, (u, v) =>
			{
				float y = Mathf.Lerp(fromY, toY, v);

				return new Vector3(reach(y, Mathf.Lerp(-1f, 1f, u)) * (Hull.HalfWidthAt(z, y) - 0.015f), y, z);
			}, 2, 18, 0.03f, false);
		}

		private static void DrawSeat(CampMeshSketch sketch, SeaplaneMaterials materials, Vector3 floor)
		{
			Quaternion lean = Quaternion.Euler(-10f, 0f, 0f);
			Vector3 hinge = floor + new Vector3(0f, 0.42f, -0.2f);

			foreach (float side in new[] { -1f, 1f })
			{
				sketch.Box(materials.Details.Steel, floor + new Vector3(side * 0.17f, 0.15f, 0f), new Vector3(0.03f, 0.3f, 0.36f), 0.005f);
				sketch.Box(materials.Details.Rubber, floor + new Vector3(side * 0.12f, 0.452f, 0.02f), new Vector3(0.18f, 0.008f, 0.045f), 0.002f, Quaternion.Euler(0f, side * 14f, 0f));
			}

			sketch.Box(materials.Fabric, floor + new Vector3(0f, 0.37f, 0.02f), new Vector3(0.45f, 0.15f, 0.46f), 0.04f);
			sketch.Box(materials.Fabric, hinge + lean * new Vector3(0f, 0.3f, 0f), new Vector3(0.44f, 0.6f, 0.12f), 0.04f, lean);
			sketch.Box(materials.Interior, hinge + lean * new Vector3(0f, 0.68f, 0.005f), new Vector3(0.28f, 0.19f, 0.1f), 0.035f, lean);
			sketch.Box(materials.Details.Brass, floor + new Vector3(0f, 0.456f, 0.04f), new Vector3(0.05f, 0.014f, 0.045f), 0.003f);
		}

		private static void AddDoors(CampAssembly plane, SeaplaneMaterials materials, Transform hull, Opening door)
		{
			Opening glass = new Opening(-2.16f, -1.78f, 360f - Hull.AngleAt(0f, WindowLowY), 360f - Hull.AngleAt(0f, WindowHighY));
			List<Opening> shapes = new List<Opening> { door, glass };
			float[] rows = Rows(door.FromZ, door.ToZ, 0.15f, shapes);
			float[] angles = Grid(door.FromAngle, door.ToAngle, 7.5f, new[] { glass.FromAngle, glass.ToAngle, 360f - StripeTop(), 360f - StripeBottom() });
			Vector3 hinge = Hull.Point(DoorFront, 270f);
			plane.Part("Door", hull, hinge, sketch =>
			{
				sketch.Shell(Hull.Point, Hull.Center, null, rows, angles, (z, angle) => !glass.Contains(z, angle),
					(z, angle) => Livery(materials, angle), materials.Interior, SkinThickness);
				sketch.Shell(Hull.Point, Hull.Center, null, rows, angles, glass.Contains, (z, angle) => materials.Glass, materials.Glass, 0.012f);
				DrawFrames(sketch, materials.Details.Steel, new List<Opening> { glass });
				Vector3 handle = Hull.Point(-2.2f, 360f - Hull.AngleAt(0f, 1.95f));
				sketch.Box(materials.Details.Steel, handle + Vector3.left * 0.025f, new Vector3(0.025f, 0.03f, 0.15f), 0.006f);
				sketch.Box(materials.Details.Steel, handle + Vector3.right * (SkinThickness + 0.02f), new Vector3(0.025f, 0.03f, 0.15f), 0.006f);
			});

			Vector3 pin = new Vector3(0.295f, FloorY + 0.02f, CockpitZ + 0.02f);
			plane.Part("Cockpit_Door", hull, pin, sketch =>
			{
				Vector3 center = pin + new Vector3(-0.29f, 0.78f, 0f);
				sketch.Box(materials.Interior, center, new Vector3(0.57f, 1.56f, 0.025f), 0.005f);
				sketch.Box(materials.Details.Brass, center + new Vector3(-0.24f, 0f, 0f), new Vector3(0.03f, 0.1f, 0.08f), 0.005f);
			}).localRotation = Quaternion.Euler(0f, 92f, 0f);
		}

		private static void AddDashboard(CampAssembly plane, SeaplaneMaterials materials, Transform hull)
		{
			const float Face = 0.03f;
			const float DialRadius = 0.066f;
			StationMaterials details = materials.Details;
			Vector3 center = new Vector3(0f, DashY, DashZ);
			string[] names = { "Clock_Minute", "Compass", "Altimeter", "Speed", "Fuel", "Climb" };
			float[] readings = { -64f, 38f, -110f, 72f, -30f, 96f };
			Vector3[] dials = new Vector3[names.Length];

			for (int index = 0; index < dials.Length; index++)
			{
				dials[index] = center + new Vector3(0.52f - index % 3 * 0.17f, index < 3 ? 0.085f : -0.085f, Face);
			}

			Transform dash = plane.Part("Dashboard", hull, center, sketch =>
			{
				sketch.Box(details.Panel, center, new Vector3(1.26f, 0.36f, Face * 2f), 0.01f);
				sketch.Box(details.Rubber, center + new Vector3(0f, 0.19f, 0.03f), new Vector3(1.28f, 0.03f, 0.16f), 0.01f);
				sketch.Box(details.Panel, center + new Vector3(0f, -0.5f, 0.02f), new Vector3(0.2f, 0.66f, 0.14f), 0.012f);
				sketch.Box(details.Rubber, center + new Vector3(-0.32f, 0.05f, Face), new Vector3(0.34f, 0.12f, 0.004f), 0.001f);

				for (int index = 0; index < dials.Length; index++)
				{
					sketch.Ring(details.Steel, dials[index], Vector3.forward, DialRadius, DialRadius + 0.01f, 0.014f, 28);
					sketch.Drum(details.Ivory, dials[index], dials[index] + Vector3.forward * 0.003f, DialRadius, 0.0005f, 28);
					StationItems.DrawTicks(sketch, details.Rubber, dials[index] + Vector3.forward * 0.004f, DialRadius - 0.011f, index == 0 ? 165f : 135f, index == 0 ? 12 : 9);
				}

				sketch.Box(details.Red, dials[1] + new Vector3(0f, DialRadius - 0.026f, 0.004f), new Vector3(0.01f, 0.01f, 0.002f), 0.0004f, Quaternion.Euler(0f, 0f, 45f));
			});

			for (int index = 0; index < dials.Length; index++)
			{
				Vector3 pivot = dials[index] + Vector3.forward * 0.008f;
				AddNeedle(plane, details, dash, "Needle_" + names[index], pivot, 0.046f, readings[index]);
			}

			AddNeedle(plane, details, dash, "Needle_Clock_Hour", dials[0] + Vector3.forward * 0.006f, 0.028f, 40f);
			Vector3 radio = center + new Vector3(-0.32f, 0.05f, Face);
			plane.Part("Radio", dash, radio, sketch =>
			{
				sketch.Box(details.Enamel, radio + Vector3.forward * 0.02f, new Vector3(0.32f, 0.1f, 0.05f), 0.006f);
				sketch.Box(details.Ivory, radio + new Vector3(0.03f, 0.018f, 0.046f), new Vector3(0.14f, 0.03f, 0.004f), 0.001f);

				foreach (float x in new[] { -0.12f, -0.075f, 0.13f })
				{
					sketch.Drum(details.Rubber, radio + new Vector3(x, 0f, 0.045f), radio + new Vector3(x, 0f, 0.064f), 0.016f, 0.003f, 16);
				}

				for (int slot = 0; slot < 3; slot++)
				{
					sketch.Box(details.Rubber, radio + new Vector3(0.03f, -0.012f - slot * 0.011f, 0.046f), new Vector3(0.14f, 0.004f, 0.003f), 0.0008f);
				}
			});
			Vector3 throttle = center + new Vector3(0f, -0.2f, 0.09f);
			plane.Part("Throttle", dash, throttle, sketch =>
			{
				sketch.Drum(details.Steel, throttle, throttle + new Vector3(0f, 0.03f, 0.12f), 0.009f, 0.002f, 12);
				sketch.Drum(details.Red, throttle + new Vector3(-0.035f, 0.032f, 0.125f), throttle + new Vector3(0.035f, 0.032f, 0.125f), 0.02f, 0.006f, 16);
			});

			foreach (float side in new[] { -1f, 1f })
			{
				Vector3 yoke = center + new Vector3(side * 0.43f, -0.2f, 0f);
				plane.Part(side > 0f ? "Yoke_Left" : "Yoke_Right", dash, yoke, sketch =>
				{
					Vector3 hub = yoke + new Vector3(0f, 0.02f, 0.2f);
					sketch.Drum(details.Steel, yoke - Vector3.forward * 0.03f, hub, 0.016f, 0.002f, 14);
					Vector3[] path = new Vector3[25];
					float[] radii = new float[path.Length];

					for (int index = 0; index < path.Length; index++)
					{
						float angle = Mathf.Lerp(-145f, 145f, index / (path.Length - 1f)) * Mathf.Deg2Rad;
						path[index] = hub + new Vector3(Mathf.Sin(angle) * 0.14f, -Mathf.Cos(angle) * 0.12f, 0f);
						radii[index] = 0.014f;
					}

					sketch.Tube(details.Rubber, details.Rubber, path, radii, 10);
					sketch.Box(details.Rubber, hub, new Vector3(0.27f, 0.035f, 0.022f), 0.006f);
					sketch.Box(details.Rubber, hub - Vector3.up * 0.06f, new Vector3(0.035f, 0.12f, 0.02f), 0.005f);
				});
			}

			dash.localRotation = Quaternion.Euler(0f, FacingBack, 0f);
		}

		private static void AddNeedle(CampAssembly plane, StationMaterials details, Transform dash, string name, Vector3 pivot, float length, float reading)
		{
			plane.Part(name, dash, pivot, sketch =>
			{
				sketch.Box(details.Red, pivot + Vector3.up * (length * 0.4f), new Vector3(0.0045f, length, 0.002f), 0.0004f);
				sketch.Drum(details.Rubber, pivot - Vector3.forward * 0.002f, pivot + Vector3.forward * 0.003f, 0.007f, 0.0008f, 12);
			}).localRotation = Quaternion.Euler(0f, 0f, reading);
		}

		private static void AddEngine(CampAssembly plane, SeaplaneMaterials materials, Transform hull)
		{
			const int Cylinders = 7;
			StationMaterials details = materials.Details;
			Vector3 axis = new Vector3(0f, EngineY, 0f);
			plane.Part("Engine", hull, Vector3.zero, sketch =>
			{
				sketch.Shell(Cowl.Point, Cowl.Center, null, Rows(3.7f, 5.4f, 0.1f, new List<Opening>()), Grid(0f, 360f, 9f, new float[0]), (z, angle) => true,
					(z, angle) => z > 5.1f ? materials.Coral : materials.Blue, details.Panel, 0.04f);
				sketch.Drum(details.Panel, axis + Vector3.forward * 4.4f, axis + Vector3.forward * 4.5f, 0.63f, 0.01f, 32);
				sketch.Drum(details.Steel, axis + Vector3.forward * 4.5f, axis + Vector3.forward * 5.3f, 0.19f, 0.04f, 24);

				for (int index = 0; index < Cylinders; index++)
				{
					Vector3 outward = Quaternion.Euler(0f, 0f, index * 360f / Cylinders) * Vector3.up;
					Vector3 root = axis + Vector3.forward * 4.95f;
					sketch.Drum(details.Steel, root + outward * 0.15f, root + outward * 0.56f, 0.085f, 0.01f, 16);

					for (int fin = 0; fin < 5; fin++)
					{
						sketch.Drum(details.Panel, root + outward * (0.26f + fin * 0.05f), root + outward * (0.28f + fin * 0.05f), 0.115f, 0.004f, 16);
					}
				}

				sketch.Drum(details.Steel, new Vector3(0.42f, 1.42f, 4.2f), new Vector3(0.46f, 1.26f, 3.5f), 0.06f, 0.006f, 18);
			});
			Vector3 hub = axis + Vector3.forward * PropellerZ;
			plane.Part("Propeller", hull, hub, sketch =>
			{
				sketch.Lathe(materials.Coral, hub, Vector3.forward, new[]
				{
					new Vector2(0f, -0.22f), new Vector2(0.17f, -0.22f), new Vector2(0.19f, -0.05f), new Vector2(0.18f, 0.12f),
					new Vector2(0.14f, 0.27f), new Vector2(0.08f, 0.38f), new Vector2(0f, 0.43f)
				}, 28);

				for (int blade = 0; blade < 3; blade++)
				{
					Quaternion turn = Quaternion.Euler(0f, 0f, blade * 120f);
					sketch.Shell((share, angle) => hub + turn * BladePoint(share, angle), share => hub + turn * new Vector3(0f, 0.12f + share * 1.03f, 0f), null,
						Grid(0f, 1f, 0.07f, new[] { 0.86f }), Grid(0f, 360f, 20f, new float[0]), (share, angle) => true,
						(share, angle) => share > 0.86f ? materials.Cream : details.Panel, details.Panel, 0.002f);
				}
			});
		}

		private static Vector3 BladePoint(float share, float degrees)
		{
			float angle = degrees * Mathf.Deg2Rad;
			float rounding = share > 0.88f ? Mathf.Sqrt(Mathf.Max(0.001f, 1f - Mathf.Pow((share - 0.88f) / 0.12f, 2f))) : 1f;
			float width = Mathf.Lerp(0.055f, 0.105f, Mathf.Sin(Mathf.Min(share * 1.5f, 1f) * Mathf.PI * 0.5f)) * rounding;
			Vector3 flat = new Vector3(Mathf.Cos(angle) * width, 0f, Mathf.Sin(angle) * Mathf.Lerp(0.04f, 0.012f, share) * rounding);

			return new Vector3(0f, 0.12f + share * 1.03f, 0f) + Quaternion.Euler(0f, Mathf.Lerp(50f, 18f, share), 0f) * flat;
		}

		private static Transform AddTail(CampAssembly plane, SeaplaneMaterials materials, bool isTorn)
		{
			Vector3? hole = isTorn ? new Vector3(-3.7f, 285f, 0f) : (Vector3?)null;
			List<Opening> cuts = new List<Opening>();

			if (isTorn)
			{
				cuts.Add(HoleOpening(hole.Value));
			}

			Transform tail = plane.Part("Tail", plane.Model, Vector3.zero, sketch =>
			{
				sketch.Shell(Hull.Point, Hull.Center, (z, angle) => WarpHull(z, angle, hole, isTorn ? 1f : 0f), Rows(TailZ, SplitZ, 0.16f, cuts), Angles(cuts),
					(z, angle) => !IsInside(cuts, z, angle), (z, angle) => Livery(materials, angle), materials.Interior, SkinThickness);
				Foil fin = new Foil(new Vector3(0f, 2.62f, -4.1f), Vector3.up, Vector3.right, 1.38f, 1.75f, 0.95f, 0.55f, 0.15f);
				DrawFoil(sketch, fin, 0f, fin.Length, false, false, share => materials.Coral);

				foreach (float side in new[] { -1f, 1f })
				{
					Foil stabilizer = new Foil(new Vector3(0f, 2.68f, -4.6f), Vector3.right * side, Vector3.up, 2.35f, 1.15f, 0.75f, 0.16f, 0.13f);
					DrawFoil(sketch, stabilizer, 0f, stabilizer.Length, false, false, share => share > 0.82f ? materials.Coral : materials.Cream);
					DrawSeventeen(sketch, materials.Cream, new Vector3(side * 0.066f, 3.42f, -5.02f), side);
				}
			});
			plane.Block(new Vector3(0f, 2.35f, -4.3f), new Vector3(1.1f, 1.3f, 3f));
			plane.Block(new Vector3(0f, 2.68f, -5.1f), new Vector3(4.7f, 0.14f, 1f));

			return tail;
		}

		private static void DrawSeventeen(CampMeshSketch sketch, Material material, Vector3 center, float side)
		{
			const float Height = 0.42f;
			Vector3 right = Vector3.forward * side;
			Quaternion face = Quaternion.LookRotation(Vector3.right * side);
			Vector3 stroke = new Vector3(0.075f, Height, 0.03f);
			sketch.Box(material, center - right * 0.17f, stroke, 0.006f, face);
			Vector3 seven = center + right * 0.12f;
			sketch.Box(material, seven + Vector3.up * (Height * 0.5f - 0.0375f), new Vector3(0.27f, 0.075f, 0.03f), 0.006f, face);
			sketch.Box(material, seven + right * 0.03f - Vector3.up * 0.015f, new Vector3(0.075f, Height - 0.03f, 0.028f), 0.006f, face * Quaternion.Euler(0f, 0f, 20f));
		}

		private static Transform AddWing(CampAssembly plane, SeaplaneMaterials materials, Transform parent, string name, float side, float from, float to, bool isRootTorn, bool isTipTorn)
		{
			Foil foil = new Foil(new Vector3(0f, 3.47f, 2.2f), new Vector3(side, 0.022f, 0f), Vector3.up, WingSpan, 1.95f, 1.45f, 0.02f, 0.25f);
			Transform wing = plane.Part(name, parent, Vector3.zero, sketch =>
			{
				DrawFoil(sketch, foil, from, to, isRootTorn, isTipTorn, share => share > 0.86f ? materials.Coral : materials.Cream);

				if (to < WingSpan)
				{
					return;
				}

				foreach (float z in new[] { 1.75f, 0.95f })
				{
					Vector3 outer = new Vector3(side * 3.5f, 3.47f, z);
					Vector3 inner = Vector3.Lerp(new Vector3(side * 0.88f, 1.62f, z * 0.8f), outer, isRootTorn ? 0.55f : 0f);
					sketch.Drum(materials.Blue, inner, outer, 0.045f, 0.006f, 16);
				}

				Material lamp = side < 0f ? materials.Details.Red : materials.Details.WaveMint;
				sketch.Drum(lamp, foil.Center(WingSpan - 0.12f) + Vector3.up * 0.03f, foil.Center(WingSpan - 0.12f) + Vector3.up * 0.1f, 0.04f, 0.015f, 16);
			});
			float middle = (from + to) * 0.5f;
			plane.Block(new Vector3(side * middle, 3.47f + middle * 0.022f, 1.3f), new Vector3(to - from, 0.24f, 1.7f));

			return wing;
		}

		private static Transform AddFloat(CampAssembly plane, SeaplaneMaterials materials, string name, float side)
		{
			HullLoft loft = new HullLoft(
				new[] { -3.3f, -2.2f, -0.6f, 1f, 2.6f, 3.6f, 4.1f },
				new[] { 0.08f, 0.27f, 0.37f, 0.38f, 0.36f, 0.24f, 0.05f },
				new[] { 0.56f, 0.24f, 0.03f, 0f, 0.05f, 0.3f, 0.62f },
				new[] { 0.78f, 0.84f, 0.86f, 0.86f, 0.86f, 0.84f, 0.76f },
				new[] { 2f, 2.3f, 2.6f, 2.6f, 2.5f, 2.2f, 2f }, side * FloatX);
			Transform pontoon = plane.Part(name, sketch =>
			{
				sketch.Shell(loft.Point, loft.Center, null, Rows(-3.3f, 4.1f, 0.2f, new List<Opening>()), Grid(0f, 360f, 10f, new[] { 95f, 265f }), (z, angle) => true,
					(z, angle) => angle > 95f && angle < 265f ? materials.Blue : materials.Cream, materials.Interior, 0.03f);
				sketch.Drum(materials.Details.Rubber, loft.Center(4.06f), loft.Center(4.06f) + Vector3.forward * 0.1f, 0.09f, 0.03f, 18);
				sketch.Drum(materials.Cream, loft.Center(-3.28f), loft.Center(-3.28f) - Vector3.forward * 0.05f, 0.095f, 0.02f, 18);
				sketch.Box(materials.Details.Rubber, new Vector3(side * FloatX, 0.862f, -0.6f), new Vector3(0.36f, 0.012f, 4f), 0.004f);

				foreach (float z in new[] { 2.1f, -1.2f })
				{
					sketch.Drum(materials.Blue, new Vector3(side * FloatX, 0.8f, z), new Vector3(side * 0.62f, 1.32f, z), 0.045f, 0.005f, 16);
				}

				sketch.Drum(materials.Blue, new Vector3(side * FloatX, 0.8f, 2.1f), new Vector3(side * 0.62f, 1.32f, 0.2f), 0.032f, 0.005f, 14);
			});
			plane.Block(new Vector3(side * FloatX, 0.43f, 0.3f), new Vector3(0.72f, 0.86f, 6.6f));

			return pontoon;
		}

		private static void AddHullAnchors(CampAssembly plane)
		{
			float doorZ = (DoorBack + DoorFront) * 0.5f;

			for (int row = 0; row < RowCount; row++)
			{
				plane.Anchor("seat_" + (row * 2 + 1), new Vector3(-SeatX, FloorY + 0.44f, SeatZ(row)), 0f);
				plane.Anchor("seat_" + (row * 2 + 2), new Vector3(SeatX, FloorY + 0.44f, SeatZ(row)), 0f);
			}

			plane.Anchor("pilot", new Vector3(-0.43f, FloorY + 0.44f, PilotZ), 0f);
			plane.Anchor("copilot", new Vector3(0.43f, FloorY + 0.44f, PilotZ), 0f);
			plane.Anchor("instruments", new Vector3(0f, FloorY, 2.35f), 0f);
			plane.Anchor("radio", new Vector3(0.32f, DashY + 0.05f, DashZ - 0.08f), 0f);
			plane.Anchor("door_inside", new Vector3(-0.35f, FloorY, doorZ), -90f);
			plane.Anchor("door_handle", new Vector3(-0.98f, 1.95f, -2.2f), 90f);
		}

		private static void AddHullColliders(CampAssembly plane)
		{
			plane.Block(new Vector3(0f, 1.25f, 0.4f), new Vector3(1.6f, 0.2f, 6f));
			plane.Block(new Vector3(0f, 3.33f, -0.2f), new Vector3(1.6f, 0.1f, 4.6f));
			plane.Block(new Vector3(0.93f, 2.25f, 0.4f), new Vector3(0.08f, 1.9f, 6f));
			plane.Block(new Vector3(-0.93f, 2.25f, 0.95f), new Vector3(0.08f, 1.9f, 5.1f));
			plane.Block(new Vector3(-0.93f, 2.25f, -2.54f), new Vector3(0.08f, 1.9f, 0.42f));
			plane.Block(new Vector3(0f, 2.25f, RearWallZ), new Vector3(1.8f, 1.9f, 0.08f));
			plane.Block(new Vector3(-0.62f, 2.25f, CockpitZ), new Vector3(0.6f, 1.9f, 0.06f));
			plane.Block(new Vector3(0.62f, 2.25f, CockpitZ), new Vector3(0.6f, 1.9f, 0.06f));
			plane.Block(new Vector3(0f, 1.95f, 4.3f), new Vector3(1.3f, 1.3f, 2.2f));

			for (int row = 0; row < RowCount; row++)
			{
				plane.Block(new Vector3(-SeatX, FloorY + 0.35f, SeatZ(row)), new Vector3(0.46f, 0.7f, 0.5f));
				plane.Block(new Vector3(SeatX, FloorY + 0.35f, SeatZ(row)), new Vector3(0.46f, 0.7f, 0.5f));
			}

			plane.Block(new Vector3(-0.43f, FloorY + 0.35f, PilotZ), new Vector3(0.46f, 0.7f, 0.5f));
			plane.Block(new Vector3(0.43f, FloorY + 0.35f, PilotZ), new Vector3(0.46f, 0.7f, 0.5f));
		}

		private static float SeatZ(int row)
		{
			return 1.2f - row * 0.8f;
		}

		private static float StripeTop()
		{
			return Hull.AngleAt(0f, 2.02f);
		}

		private static float StripeBottom()
		{
			return Hull.AngleAt(0f, 1.86f);
		}

		private static Material Livery(SeaplaneMaterials materials, float angle)
		{
			float fromTop = angle > 180f ? 360f - angle : angle;

			return fromTop < StripeTop() ? materials.Cream : fromTop < StripeBottom() ? materials.Coral : materials.Blue;
		}

		private static Opening DoorOpening()
		{
			return new Opening(DoorBack, DoorFront, 360f - Hull.AngleAt(0f, DoorBottomY), 360f - Hull.AngleAt(0f, DoorTopY));
		}

		private static List<Opening> Windows(int brokenPane)
		{
			List<Opening> openings = new List<Opening>();
			float high = Hull.AngleAt(0f, WindowHighY);
			float low = Hull.AngleAt(0f, WindowLowY);

			for (int row = 0; row < RowCount; row++)
			{
				openings.Add(new Opening(SeatZ(row) - WindowHalf, SeatZ(row) + WindowHalf, high, low));
				openings.Add(new Opening(SeatZ(row) - WindowHalf, SeatZ(row) + WindowHalf, 360f - low, 360f - high));
			}

			if (brokenPane < 0)
			{
				openings.AddRange(BrokenWindows());
			}

			openings.Add(new Opening(2.45f, 3.28f, 5f, 48f));
			openings.Add(new Opening(2.2f, 3f, 56f, 88f));
			openings.Add(new Opening(2.2f, 3f, 272f, 304f));

			return openings;
		}

		private static List<Opening> BrokenWindows()
		{
			return new List<Opening> { new Opening(2.45f, 3.28f, 312f, 355f) };
		}

		private static Opening HoleOpening(Vector3 hole)
		{
			return new Opening(hole.x - 0.4f, hole.x + 0.4f, hole.y - 15f, hole.y + 15f);
		}

		private static Vector2 WarpHull(float z, float angle, Vector3? hole, float tear)
		{
			Vector2 point = new Vector2(z, angle);

			if (!hole.HasValue)
			{
				return point;
			}

			float reach = Mathf.Clamp01(1f - Mathf.Abs(z - SplitZ) / 0.45f) * tear;
			point.x += reach * 0.2f * Jag(angle);
			float across = Mathf.Abs(z - hole.Value.x) / 0.4f;
			float around = Mathf.Abs(angle - hole.Value.y) / 15f;
			float distance = Mathf.Max(across, around);

			if (distance < 2f)
			{
				float turn = Mathf.Atan2((angle - hole.Value.y) / 15f, (z - hole.Value.x) / 0.4f) * Mathf.Rad2Deg;
				float push = -0.3f + 0.34f * Jag(turn * 1.4f + 200f);
				push *= Mathf.Clamp01(2f - distance);
				point.x += (z - hole.Value.x) * push;
				point.y += (angle - hole.Value.y) * push;
			}

			return point;
		}

		private static float Jag(float angle)
		{
			float wide = Mathf.PingPong(angle / 21f, 1f) * 2f - 1f;
			float narrow = Mathf.PingPong(angle / 8.5f + 0.3f, 1f) * 2f - 1f;

			return wide * 0.62f + narrow * 0.38f;
		}

		private static bool IsInside(List<Opening> openings, float z, float angle)
		{
			foreach (Opening opening in openings)
			{
				if (opening.Contains(z, angle))
				{
					return true;
				}
			}

			return false;
		}

		private static float[] Rows(float from, float to, float step, List<Opening> openings)
		{
			List<float> breaks = new List<float>();

			foreach (Opening opening in openings)
			{
				breaks.Add(opening.FromZ);
				breaks.Add(opening.ToZ);
			}

			return Grid(from, to, step, breaks);
		}

		private static float[] Angles(List<Opening> openings)
		{
			List<float> breaks = new List<float> { StripeTop(), StripeBottom(), 360f - StripeTop(), 360f - StripeBottom() };

			foreach (Opening opening in openings)
			{
				breaks.Add(opening.FromAngle);
				breaks.Add(opening.ToAngle);
			}

			return Grid(0f, 360f, 8f, breaks);
		}

		private static float[] Grid(float from, float to, float step, IEnumerable<float> breaks)
		{
			const float Tolerance = 0.0005f;
			List<float> knots = new List<float> { from, to };

			foreach (float value in breaks)
			{
				if (value > from + Tolerance && value < to - Tolerance)
				{
					knots.Add(value);
				}
			}

			knots.Sort();
			List<float> result = new List<float> { from };

			for (int index = 1; index < knots.Count; index++)
			{
				float length = knots[index] - knots[index - 1];

				if (length < Tolerance)
				{
					continue;
				}

				int count = Mathf.CeilToInt(length / step - Tolerance);

				for (int part = 1; part <= count; part++)
				{
					result.Add(knots[index - 1] + length * part / count);
				}
			}

			return result.ToArray();
		}

		private static void DrawFrames(CampMeshSketch sketch, Material material, List<Opening> openings)
		{
			const int Steps = 6;

			foreach (Opening opening in openings)
			{
				Vector2[] corners =
				{
					new Vector2(opening.FromZ, opening.FromAngle), new Vector2(opening.ToZ, opening.FromAngle),
					new Vector2(opening.ToZ, opening.ToAngle), new Vector2(opening.FromZ, opening.ToAngle)
				};
				Vector3[] path = new Vector3[Steps * corners.Length + 1];
				float[] radii = new float[path.Length];

				for (int index = 0; index < path.Length; index++)
				{
					int side = index / Steps % corners.Length;
					Vector2 point = Vector2.Lerp(corners[side], corners[(side + 1) % corners.Length], index % Steps / (float)Steps);
					path[index] = Hull.Point(point.x, point.y);
					radii[index] = 0.016f;
				}

				sketch.Tube(material, material, path, radii, 8);
			}
		}

		private static void DrawHoop(CampMeshSketch sketch, Material material, float z)
		{
			Vector3[] path = new Vector3[49];
			float[] radii = new float[path.Length];

			for (int index = 0; index < path.Length; index++)
			{
				path[index] = Hull.Point(z, index * 7.5f);
				radii[index] = 0.018f;
			}

			sketch.Tube(material, material, path, radii, 8);
		}

		private static void DrawFoil(CampMeshSketch sketch, Foil foil, float from, float to, bool isRootTorn, bool isTipTorn, Func<float, Material> color)
		{
			Material inner = color(0f);
			sketch.Shell(foil.Point, foil.Center, (distance, angle) =>
			{
				float root = isRootTorn ? Mathf.Clamp01(1f - (distance - from) / 0.6f) : 0f;
				float tip = isTipTorn ? Mathf.Clamp01(1f - (to - distance) / 0.6f) : 0f;

				return new Vector2(distance + (root + tip) * 0.28f * Jag(angle), angle);
			}, Grid(from, to, 0.35f, new[] { foil.Length * 0.82f, foil.Length * 0.86f, foil.Length - 0.35f, foil.Length - 0.2f, foil.Length - 0.1f, foil.Length - 0.04f }),
				Grid(0f, 360f, 12f, new float[0]), (distance, angle) => true, (distance, angle) => color(distance / foil.Length), inner, 0.012f);
		}

		private readonly struct Opening
		{
			public Opening(float fromZ, float toZ, float fromAngle, float toAngle)
			{
				FromZ = fromZ;
				ToZ = toZ;
				FromAngle = fromAngle;
				ToAngle = toAngle;
			}

			public float FromZ { get; }

			public float ToZ { get; }

			public float FromAngle { get; }

			public float ToAngle { get; }

			public bool Contains(float z, float angle)
			{
				return z > FromZ && z < ToZ && angle > FromAngle && angle < ToAngle;
			}
		}

		private sealed class Foil
		{
			private const float TipRounding = 0.35f;

			private readonly Vector3 _root;
			private readonly Vector3 _along;
			private readonly Vector3 _up;
			private readonly float _rootChord;
			private readonly float _tipChord;
			private readonly float _sweep;
			private readonly float _thickness;

			public Foil(Vector3 root, Vector3 along, Vector3 up, float length, float rootChord, float tipChord, float sweep, float thickness)
			{
				_root = root;
				_along = along;
				_up = up;
				Length = length;
				_rootChord = rootChord;
				_tipChord = tipChord;
				_sweep = sweep;
				_thickness = thickness;
			}

			public float Length { get; }

			public Vector3 Center(float distance)
			{
				return _root + _along * distance - Vector3.forward * (_sweep * distance + Chord(distance) * 0.45f);
			}

			public Vector3 Point(float distance, float degrees)
			{
				float angle = degrees * Mathf.Deg2Rad;
				float round = Rounding(distance);
				float share = (1f + Mathf.Cos(angle)) * 0.5f;
				float lift = Mathf.Sin(angle) * (0.3f + 0.7f * share) * _thickness * 0.62f * round;

				return Center(distance) + Vector3.forward * ((share - 0.55f) * Chord(distance) * Mathf.Lerp(0.55f, 1f, round)) + _up * lift;
			}

			private float Chord(float distance)
			{
				return Mathf.Lerp(_rootChord, _tipChord, distance / Length);
			}

			private float Rounding(float distance)
			{
				float share = Mathf.Clamp01((distance - Length + TipRounding) / TipRounding);

				return Mathf.Sqrt(Mathf.Max(0.0004f, 1f - share * share));
			}
		}
	}
}
