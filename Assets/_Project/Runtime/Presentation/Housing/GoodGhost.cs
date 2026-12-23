using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Presentation.Housing
{
	public sealed class GoodGhost : IDisposable
	{
		private readonly GameObject _root;
		private readonly List<(Renderer Renderer, Material[] Own)> _parts = new List<(Renderer, Material[])>();
		private Material _tint;

		public GoodGhost(Transform parent, HomeGoodsAsset.Entry entry)
		{
			_root = new GameObject("Ghost " + entry.Id);
			_root.transform.SetParent(parent, false);

			foreach (HomeGoodsAsset.Part part in entry.Parts)
			{
				GameObject instance = UnityEngine.Object.Instantiate(part.Prefab, _root.transform);
				instance.transform.SetLocalPositionAndRotation(part.Position, Quaternion.identity);

				foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
				{
					collider.enabled = false;
				}

				foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
				{
					renderer.shadowCastingMode = ShadowCastingMode.Off;
					_parts.Add((renderer, renderer.sharedMaterials));
				}
			}
		}

		public void Show(Vector3 position, int turns, Material tint)
		{
			_root.transform.SetLocalPositionAndRotation(position, HomeFurniture.RotationOf(turns));
			_root.SetActive(true);

			if (_tint == tint)
			{
				return;
			}

			_tint = tint;

			foreach ((Renderer renderer, Material[] own) in _parts)
			{
				Material[] materials = (Material[])own.Clone();

				if (tint != null)
				{
					Array.Fill(materials, tint);
				}

				renderer.sharedMaterials = materials;
			}
		}

		public void Hide()
		{
			if (_root != null)
			{
				_root.SetActive(false);
			}
		}

		public void Dispose()
		{
			if (_root != null)
			{
				UnityEngine.Object.Destroy(_root);
			}
		}
	}
}
