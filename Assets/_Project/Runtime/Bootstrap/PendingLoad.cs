using System;
using LifeSim.Application.Session;
using UnityEngine;

namespace LifeSim.Bootstrap
{
	[DisallowMultipleComponent]
	public sealed class PendingLoad : MonoBehaviour
	{
		private GameSessionSnapshot _snapshot;

		public bool IsFromOlderSave { get; private set; }

		public static void Create(GameSessionSnapshot snapshot, bool isFromOlderSave)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			Discard();
			GameObject holder = new GameObject(nameof(PendingLoad));
			DontDestroyOnLoad(holder);
			PendingLoad pending = holder.AddComponent<PendingLoad>();
			pending._snapshot = snapshot;
			pending.IsFromOlderSave = isFromOlderSave;
		}

		public static bool TryTake(out GameSessionSnapshot snapshot, out bool isFromOlderSave)
		{
			PendingLoad pending = Find();
			snapshot = pending == null ? null : pending._snapshot;
			isFromOlderSave = pending != null && pending.IsFromOlderSave;
			Discard();

			return snapshot != null;
		}

		public static void Discard()
		{
			PendingLoad pending = Find();

			if (pending != null)
			{
				pending._snapshot = null;
				Destroy(pending.gameObject);
			}
		}

		private static PendingLoad Find()
		{
			foreach (PendingLoad pending in FindObjectsByType<PendingLoad>())
			{
				if (pending._snapshot != null)
				{
					return pending;
				}
			}

			return null;
		}
	}
}
