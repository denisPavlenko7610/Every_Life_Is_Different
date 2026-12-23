using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LifeSim.Presentation.Housing
{
	public sealed class YardStructure
	{
		public const float PoolDepth = 1.6f;
		public const float WaterLevel = -0.12f;
		public const string ExclusionName = "Pool exclusion";

		private const int Lawn = 1;
		private const float LawnLevel = 0.012f;
		private const float PathHeight = 0.04f;
		private const float CopingHeight = 0.1f;
		private const int CopingStepsPerCell = 2;
		private const float ExclusionMargin = 0.2f;
		private const float ExclusionHeight = 2f;
		private const float BushRadius = 0.4f;
		private const float BushHeight = 0.8f;
		private const float SmallestPlant = 0.92f;
		private const float PlantGrowth = 0.16f;
		private const float LadderDepth = 1.25f;
		private const string NotWalkable = "Not Walkable";

		private readonly HomeParts _parts;
		private readonly HomePlan _plan;
		private readonly HomeStyle _style;

		private YardStructure(HomeParts parts, HomePlan plan, HomeStyle style)
		{
			_parts = parts;
			_plan = plan;
			_style = style;
			Ground();
			Pool();
			Fences();
			Plants();
		}

		public static void Build(HomeParts parts, HomePlan plan, HomeStyle style)
		{
			_ = new YardStructure(parts, plan, style);
		}

		private bool IsPool(int x, int z)
		{
			return _plan.GroundAt(x, z) == HomeGround.Pool;
		}

		private List<RectInt> CellsOf(HomeGround ground)
		{
			return CellRects.Of(_plan.Width, _plan.Depth, (x, z) => _plan.GroundAt(x, z) == ground ? 1 : CellRects.Skipped);
		}

		private void Ground()
		{
			MeshSketch sketch = new MeshSketch();

			foreach (RectInt rect in CellRects.Of(_plan.Width, _plan.Depth, (x, z) => IsPool(x, z) ? CellRects.Skipped : Lawn))
			{
				Sheet(sketch, _style.Lawn, rect, LawnLevel);
			}

			foreach (RectInt rect in CellsOf(HomeGround.Path))
			{
				Vector3 from = _parts.At(rect.xMin, rect.yMin);
				Vector3 to = _parts.At(rect.xMax, rect.yMax);
				sketch.Box(_style.Path, (from + to) * 0.5f + Vector3.up * (PathHeight * 0.5f), to - from + Vector3.up * PathHeight);
			}

			_parts.Add("Lawn", sketch);
		}

		private void Pool()
		{
			List<RectInt> basin = CellsOf(HomeGround.Pool);

			if (basin.Count == 0)
			{
				return;
			}

			MeshSketch shell = new MeshSketch();
			MeshSketch water = new MeshSketch();

			foreach (RectInt rect in basin)
			{
				Sheet(shell, _style.PoolTiles, rect, -PoolDepth);
				Sheet(water, _style.Water, rect, WaterLevel);
				Exclude(rect);
			}

			foreach (PoolSide side in SidesOfPool())
			{
				Vector3 from = _parts.At(side.From.x, side.From.y);
				Vector3 to = _parts.At(side.To.x, side.To.y);
				Vector3 drop = Vector3.down * PoolDepth;
				shell.Face(_style.PoolTiles, -side.Outward, from, to, to + drop, from + drop);
			}

			Coping(shell);

			foreach (HomePool pool in HomePool.Of(_plan))
			{
				Ladder(shell, pool);
			}

			_parts.Add("Pool", shell);
			MeshRenderer surface = _parts.Add("Water", water);
			surface.shadowCastingMode = ShadowCastingMode.Off;
			surface.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();
		}

		private void Coping(MeshSketch sketch)
		{
			const int border = 1;
			int width = _plan.Width * CopingStepsPerCell + border * 2;
			int depth = _plan.Depth * CopingStepsPerCell + border * 2;
			float step = HomePlan.CellSize / CopingStepsPerCell;

			foreach (RectInt rect in CellRects.Of(width, depth, (x, z) => IsCoping(x - border, z - border) ? 1 : CellRects.Skipped))
			{
				Vector3 from = _parts.At((rect.xMin - border) * step, (rect.yMin - border) * step);
				Vector3 to = _parts.At((rect.xMax - border) * step, (rect.yMax - border) * step);
				sketch.Box(_style.Coping, (from + to) * 0.5f + Vector3.up * (CopingHeight * 0.5f), to - from + Vector3.up * CopingHeight);
			}
		}

		private bool IsCoping(int stepX, int stepZ)
		{
			if (IsPoolStep(stepX, stepZ))
			{
				return false;
			}

			for (int z = stepZ - 1; z <= stepZ + 1; z++)
			{
				for (int x = stepX - 1; x <= stepX + 1; x++)
				{
					if (IsPoolStep(x, z))
					{
						return true;
					}
				}
			}

			return false;
		}

		private bool IsPoolStep(int stepX, int stepZ)
		{
			return stepX >= 0 && stepZ >= 0 && IsPool(stepX / CopingStepsPerCell, stepZ / CopingStepsPerCell);
		}

		private List<PoolSide> SidesOfPool()
		{
			List<PoolSide> sides = new List<PoolSide>();

			for (int z = 0; z <= _plan.Depth; z++)
			{
				AddSides(sides, new Vector2Int(0, z), Vector2Int.right, Vector2Int.down, _plan.Width);
			}

			for (int x = 0; x <= _plan.Width; x++)
			{
				AddSides(sides, new Vector2Int(x, 0), Vector2Int.up, Vector2Int.left, _plan.Depth);
			}

			return sides;
		}

		private void AddSides(List<PoolSide> sides, Vector2Int line, Vector2Int along, Vector2Int before, int length)
		{
			int start = 0;
			int facing = 0;

			for (int place = 0; place <= length; place++)
			{
				Vector2Int cell = line + along * place;
				bool isAfter = place < length && IsPool(cell.x, cell.y);
				bool isBefore = place < length && IsPool(cell.x + before.x, cell.y + before.y);
				int current = isAfter == isBefore ? 0 : isAfter ? 1 : -1;

				if (current == facing)
				{
					continue;
				}

				if (facing != 0)
				{
					Vector2Int outward = before * facing;
					sides.Add(new PoolSide(line + along * start, cell, new Vector3(outward.x, 0f, outward.y)));
				}

				start = place;
				facing = current;
			}
		}

		private void Ladder(MeshSketch sketch, HomePool pool)
		{
			Vector3 middle = _parts.At(pool.Ladder.X, pool.Ladder.Z);
			sketch.Space = Matrix4x4.TRS(middle, Quaternion.LookRotation(new Vector3(pool.OutwardX, 0f, pool.OutwardZ)), Vector3.one);

			foreach (float rail in new[] { -0.28f, 0.28f })
			{
				sketch.Beam(_style.Steel, new Vector3(rail, -LadderDepth, -0.1f), new Vector3(rail, 0.82f, -0.1f), 0.05f, 0.05f);
				sketch.Beam(_style.Steel, new Vector3(rail, 0.82f, -0.12f), new Vector3(rail, 0.82f, 0.2f), 0.05f, 0.05f);
				sketch.Beam(_style.Steel, new Vector3(rail, CopingHeight, 0.18f), new Vector3(rail, 0.82f, 0.18f), 0.05f, 0.05f);
			}

			for (int rung = 0; rung < 4; rung++)
			{
				sketch.Box(_style.Steel, new Vector3(0f, -0.25f - rung * 0.28f, -0.1f), new Vector3(0.56f, 0.04f, 0.09f));
			}

			sketch.Space = Matrix4x4.identity;
		}

		private void Exclude(RectInt rect)
		{
			Vector3 from = _parts.At(rect.xMin, rect.yMin);
			Vector3 to = _parts.At(rect.xMax, rect.yMax);
			GameObject holder = _parts.Holder(ExclusionName);
			holder.transform.localPosition = (from + to) * 0.5f;
			NavMeshModifierVolume volume = holder.AddComponent<NavMeshModifierVolume>();
			volume.area = NavMesh.GetAreaFromName(NotWalkable);
			volume.center = Vector3.zero;
			volume.size = to - from + new Vector3(ExclusionMargin * 2f, ExclusionHeight, ExclusionMargin * 2f);
		}

		private void Fences()
		{
			List<HomeFenceRun> runs = HomeFenceRuns.RunsOf(_plan);

			if (runs.Count == 0)
			{
				return;
			}

			MeshSketch sketch = new MeshSketch();
			GameObject colliders = _parts.Holder("Fence colliders");

			foreach (HomeFenceRun run in runs)
			{
				float length = run.Length * HomePlan.CellSize;
				Vector3 start = _parts.At(run.Start.X, run.Start.Z);
				Quaternion rotation = Quaternion.LookRotation(run.Start.Axis == HomeAxis.X ? Vector3.forward : Vector3.left);
				sketch.Space = Matrix4x4.TRS(start, rotation, Vector3.one);

				if (run.IsGate)
				{
					FenceSketch.GatePosts(sketch, _style, run.Fence, length);
					Gate(run, start, rotation, length);
				}
				else
				{
					FenceSketch.Run(sketch, _style, run.Fence, length);
					Vector3 end = _parts.At(run.Start.Step(run.Length).X, run.Start.Step(run.Length).Z);
					float height = FenceSketch.HeightOf(run.Fence);
					float breadth = FenceSketch.BreadthOf(run.Fence);
					BoxCollider box = colliders.AddComponent<BoxCollider>();
					box.center = (start + end) * 0.5f + Vector3.up * (height * 0.5f);
					box.size = run.Start.Axis == HomeAxis.X ? new Vector3(length, height, breadth) : new Vector3(breadth, height, length);
				}
			}

			sketch.Space = Matrix4x4.identity;
			_parts.Add("Fences", sketch);
		}

		private void Gate(HomeFenceRun run, Vector3 start, Quaternion rotation, float length)
		{
			GameObject gate = _parts.Holder("Gate");
			gate.transform.SetLocalPositionAndRotation(start + rotation * Vector3.right * FenceSketch.HingeInset, rotation);
			MeshSketch leaf = new MeshSketch();
			FenceSketch.GateLeaf(leaf, _style, run.Fence, length);
			ProximityDoor.Attach(gate, _parts.Add("Leaf", leaf, gate.transform).transform, length);
		}

		private void Plants()
		{
			foreach (HomePlanting planting in _plan.SortedPlants())
			{
				int seed = planting.X * 73 + planting.Z * 151;
				GameObject plant = Object.Instantiate(_style.Plant(planting.Plant), _parts.Holder("Plant").transform);
				plant.name = planting.Plant.ToString();
				plant.transform.parent.localPosition = _parts.At(planting.X, planting.Z);
				plant.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, seed * 37 % 360, 0f));
				plant.transform.localScale = Vector3.one * (SmallestPlant + seed % 5 * 0.25f * PlantGrowth);

				if (plant.GetComponentInChildren<Collider>() == null)
				{
					CapsuleCollider body = plant.AddComponent<CapsuleCollider>();
					body.radius = BushRadius;
					body.height = BushHeight;
					body.center = Vector3.up * (BushHeight * 0.5f);
				}
			}
		}

		private void Sheet(MeshSketch sketch, Material material, RectInt rect, float level)
		{
			Vector3 lift = Vector3.up * level;
			sketch.Face(material, Vector3.up, _parts.At(rect.xMin, rect.yMin) + lift, _parts.At(rect.xMin, rect.yMax) + lift,
				_parts.At(rect.xMax, rect.yMax) + lift, _parts.At(rect.xMax, rect.yMin) + lift);
		}

		private readonly struct PoolSide
		{
			public readonly Vector2Int From;
			public readonly Vector2Int To;
			public readonly Vector3 Outward;

			public PoolSide(Vector2Int from, Vector2Int to, Vector3 outward)
			{
				From = from;
				To = to;
				Outward = outward;
			}
		}
	}
}
