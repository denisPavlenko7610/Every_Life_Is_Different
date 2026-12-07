using System;
using UnityEngine;

namespace LifeSim.Editor.Content.Localization
{
	public sealed class GameDataLocalizationImportState : ScriptableObject
	{
		[SerializeField] private string _generatedFingerprint = string.Empty;

		public string GeneratedFingerprint => _generatedFingerprint;

		public void SetGeneratedFingerprint(string fingerprint)
		{
			if (string.IsNullOrEmpty(fingerprint))
			{
				throw new ArgumentException("Generated fingerprint cannot be empty.", nameof(fingerprint));
			}

			_generatedFingerprint = fingerprint;
		}
	}
}