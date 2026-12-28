using System;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[DisallowMultipleComponent]
	public sealed class HomeFurniture : MonoBehaviour
	{
		private const string ApproachName = "Approach";
		private const string AnchorName = "Anchor";
		private const string SlotPrefix = "slot.";
		private const float QuarterTurn = 90f;

		[SerializeField] private string _itemId;
		[SerializeField] private string _goodId;
		[SerializeField] private int _x;
		[SerializeField] private int _z;
		[SerializeField] private int _turns;
		[SerializeField] private string _support;
		[SerializeField] private HomeLightMode _light;
		[SerializeField] private HomeLamp _lamp;
		[SerializeField] private InteractionPoint _point;
		[SerializeField] private Transform _approach;
		[SerializeField] private Transform _anchor;
		[SerializeField] private HomeFurniture _seat;

		public HomeFurnishing Item => new HomeFurnishing(_itemId, _goodId, _x, _z, _turns, _support, _light);

		public InteractionPoint Point => _point;

		public HomeFurniture Seat => _seat;

		public static HomeFurniture Create(Transform root, HomeFurnishing item, HomeGoodsAsset.Entry entry, Vector3 position, string idPrefix,
			Func<GameObject, Transform, GameObject> instantiate)
		{
			GameObject holder = new GameObject(item.Id);
			holder.transform.SetParent(root, false);

			foreach (HomeGoodsAsset.Part part in entry.Parts)
			{
				GameObject instance = instantiate(part.Prefab, holder.transform);
				instance.transform.SetLocalPositionAndRotation(part.Position, Quaternion.identity);
				BoxCollider body = holder.AddComponent<BoxCollider>();
				body.center = part.Position + part.Bounds.center;
				body.size = part.Bounds.size;
			}

			HomeFurniture furniture = holder.AddComponent<HomeFurniture>();
			furniture.Place(item, position);

			if (entry.IsInteractive)
			{
				furniture.AddPoint(entry, idPrefix);
			}

			if (entry.IsLamp)
			{
				furniture.AddLamp(entry.Height);
				furniture.SetLight(item.Light);
			}

			return furniture;
		}

		public static Quaternion RotationOf(int turns)
		{
			return Quaternion.Euler(0f, turns * QuarterTurn, 0f);
		}

		public void Place(HomeFurnishing item, Vector3 position)
		{
			_itemId = item.Id;
			_goodId = item.Good;
			_x = item.X;
			_z = item.Z;
			_turns = item.Turns;
			_support = item.Support;
			SetLight(item.Light);
			transform.SetLocalPositionAndRotation(position, RotationOf(item.Turns));
		}

		public void SetLight(HomeLightMode light)
		{
			_light = light;

			if (_lamp != null)
			{
				_lamp.SetMode(light);
			}
		}

		public void StandOn(HomeFurniture support)
		{
			transform.SetParent(support.transform, true);
		}

		public void UseSeat(HomeFurniture seat)
		{
			_seat = seat;

			if (seat == null)
			{
				_point.Configure(_point.TargetId, _point.DefinitionId, _point.SlotId, _approach, _anchor, _point.Actions);
			}
			else
			{
				_point.Configure(_point.TargetId, _point.DefinitionId, _point.SlotId, seat._approach, seat._anchor, _point.Actions, seat._point);
			}
		}

		private void AddPoint(HomeGoodsAsset.Entry entry, string idPrefix)
		{
			Vector3 approach = new Vector3(entry.Approach.x, 0f, entry.Approach.y);
			Quaternion facing = Quaternion.Euler(0f, entry.ApproachYaw, 0f);
			bool isPose = !Mathf.Approximately(entry.PoseHeight, 0f);
			_approach = Marker(ApproachName, approach, facing);
			_anchor = Marker(AnchorName, isPose ? new Vector3(0f, entry.PoseHeight, entry.PoseForward) : approach, isPose ? Quaternion.identity : facing);
			_point = gameObject.AddComponent<InteractionPoint>();
			_point.Configure(idPrefix + _itemId, entry.DefinitionId, idPrefix + SlotPrefix + _itemId, _approach, _anchor, entry.Actions);
		}

		private void AddLamp(float height)
		{
			_lamp = HomeLamp.Create(transform, height);
		}

		private Transform Marker(string markerName, Vector3 position, Quaternion rotation)
		{
			Transform marker = new GameObject(markerName).transform;
			marker.SetParent(transform, false);
			marker.SetLocalPositionAndRotation(position, rotation);

			return marker;
		}
	}
}
