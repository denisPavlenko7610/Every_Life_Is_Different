using System;
using UnityEngine;

namespace LifeSim.Presentation.Cameras
{
	[Serializable]
	public struct CameraPose
	{
		public Vector3 Pivot;
		public float Yaw;
		public float Pitch;
		public float ViewSize;

		public CameraPose(Vector3 pivot, float yaw, float pitch, float viewSize)
		{
			Pivot = pivot;
			Yaw = yaw;
			Pitch = pitch;
			ViewSize = viewSize;
		}
	}
}
