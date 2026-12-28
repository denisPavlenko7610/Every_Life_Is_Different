using LifeSim.Presentation.Characters;
using UnityEngine;

namespace LifeSim.Presentation.Vfx
{
	[DisallowMultipleComponent]
	public sealed class SwimWake : MonoBehaviour
	{
		private ParticleSystem _water;
		private CharacterView _swimmer;

		public void Follow(CharacterView swimmer)
		{
			_water = GetComponent<ParticleSystem>();
			_swimmer = swimmer;
			Place();
		}

		private void LateUpdate()
		{
			Place();
		}

		private void Place()
		{
			bool isInWater = _swimmer != null && _swimmer.IsInWater;

			if (isInWater)
			{
				transform.position = _swimmer.transform.position + Vector3.up * SwimMotion.RootBelowWater;
			}

			if (isInWater == _water.isEmitting)
			{
				return;
			}

			if (isInWater)
			{
				_water.Play(true);
			}
			else
			{
				_water.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}
}
