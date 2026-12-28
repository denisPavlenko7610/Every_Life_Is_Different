using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[RequireComponent(typeof(HouseCutaway))]
	[DisallowMultipleComponent]
	public sealed class HomeBuilding : MonoBehaviour
	{
		private const string StructureName = "Structure";

		[SerializeField] private string _homeId;
		[SerializeField] private Vector2 _origin;
		[SerializeField] private HomePlanSnapshot _initialPlan;
		[SerializeField] private HomeStyle _style;
		[SerializeField] private Renderer _porchRoof;
		[SerializeField] private GameObject _porch;
		[SerializeField] private RectInt _porchArea;
		[SerializeField] private Transform _structure;

		private readonly List<Mesh> _runtimeMeshes = new List<Mesh>();
		private HomePlan _shown;

		public string HomeId => _homeId;

		public HomeStyle Style => _style;

		public HouseCutaway Cutaway => GetComponent<HouseCutaway>();

		public Transform Structure => _structure;

		public bool HasPorch => _porch.activeSelf;

		public GameObject Porch => _porch;

		public RectInt PorchArea => _porchArea;

		public void Configure(Vector2 origin, HomePlan plan, HomeStyle style, Renderer porchRoof, GameObject porch, RectInt porchArea)
		{
			_origin = origin;
			_initialPlan = plan.CaptureSnapshot();
			_style = style;
			_porchRoof = porchRoof;
			_porch = porch;
			_porchArea = porchArea;
			Rebuild(plan);
		}

		public void Assign(string homeId)
		{
			_homeId = string.IsNullOrWhiteSpace(homeId)
				? throw new ArgumentException("Home id must not be empty.", nameof(homeId))
				: homeId;
		}

		public HomePlan CreateInitialPlan()
		{
			return HomePlan.TryRestore(_initialPlan, out HomePlan plan)
				? plan
				: throw new InvalidOperationException("The authored home plan is invalid; run LifeSim/World/Dress Willowbrook.");
		}

		public bool Show(HomePlan plan)
		{
			_shown ??= CreateInitialPlan();

			if (_shown.HasSameStructure(plan))
			{
				return false;
			}

			Rebuild(plan);

			return true;
		}

		public Vector2 ToPlan(Vector3 world)
		{
			Vector3 local = transform.InverseTransformPoint(world);

			return new Vector2(local.x - _origin.x, local.z - _origin.y);
		}

		public Vector3 ToLocal(float planX, float planZ)
		{
			return new Vector3(_origin.x + planX, 0f, _origin.y + planZ);
		}

		private void OnDestroy()
		{
			ReleaseMeshes();
		}

		private void Rebuild(HomePlan plan)
		{
			RemoveStructure();
			_structure = new GameObject(StructureName).transform;
			_structure.SetParent(transform, false);
			HomeStructure structure = HomeStructure.Build(_structure, plan, _style, _origin);

			if (UnityEngine.Application.isPlaying)
			{
				_runtimeMeshes.AddRange(structure.Meshes);
			}

			_porch.SetActive(IsPorchKept(plan));
			List<Renderer> roof = new List<Renderer>();

			if (_porch.activeSelf)
			{
				roof.Add(_porchRoof);
			}

			if (structure.RoofRenderer != null)
			{
				roof.Add(structure.RoofRenderer);
			}

			Cutaway.Configure(roof.ToArray(), structure.Walls, structure.Footprint);
			_shown = plan.Clone();
		}

		private void RemoveStructure()
		{
			if (_structure == null)
			{
				return;
			}

			_structure.gameObject.SetActive(false);

			if (UnityEngine.Application.isPlaying)
			{
				Destroy(_structure.gameObject);
				ReleaseMeshes();
			}
			else
			{
				DestroyImmediate(_structure.gameObject);
			}
		}

		private void ReleaseMeshes()
		{
			foreach (Mesh mesh in _runtimeMeshes)
			{
				Destroy(mesh);
			}

			_runtimeMeshes.Clear();
		}

		private bool IsPorchKept(HomePlan plan)
		{
			for (int x = _porchArea.xMin; x < _porchArea.xMax; x++)
			{
				if (!plan.HasWall(new HomeEdge(x, _porchArea.yMax, HomeAxis.X)))
				{
					return false;
				}

				for (int z = _porchArea.yMin; z < _porchArea.yMax; z++)
				{
					if (plan.FloorAt(x, z) != HomeFloor.None || plan.GroundAt(x, z) == HomeGround.Pool
						|| plan.IsBarrier(new HomeEdge(x, z, HomeAxis.X)) || plan.IsBarrier(new HomeEdge(x, z, HomeAxis.Z)))
					{
						return false;
					}
				}
			}

			return true;
		}
	}
}
