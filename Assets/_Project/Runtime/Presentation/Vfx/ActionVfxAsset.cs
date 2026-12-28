using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Vfx
{
	[CreateAssetMenu(menuName = "LifeSim/Vfx/Action Effects")]
	public sealed class ActionVfxAsset : ScriptableObject
	{
		[SerializeField] private Material _glow;
		[SerializeField] private Effect[] _effects;
		[SerializeField] private Place[] _places;

		public Material Glow => _glow;

		public ParticleSystem PrefabOf(ActionVfxCue cue)
		{
			Effect effect = Array.Find(_effects, candidate => candidate.Cue == cue);

			return effect != null && effect.Prefab != null
				? effect.Prefab
				: throw new KeyNotFoundException("The action effects asset has no prefab for " + cue + ".");
		}

		public Vector3 OffsetOf(ActionVfxCue cue, string definitionId)
		{
			Place place = Array.Find(_places, candidate => candidate.Cue == cue && candidate.DefinitionId == definitionId);

			return place != null ? place.Offset : Array.Find(_effects, candidate => candidate.Cue == cue)?.Offset ?? Vector3.zero;
		}

		[Serializable]
		public sealed class Effect
		{
			public ActionVfxCue Cue;
			public ParticleSystem Prefab;
			public Vector3 Offset;
		}

		[Serializable]
		public sealed class Place
		{
			public ActionVfxCue Cue;
			public string DefinitionId;
			public Vector3 Offset;
		}
	}
}
