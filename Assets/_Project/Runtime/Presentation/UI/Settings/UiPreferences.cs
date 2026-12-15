using System;
using LifeSim.Presentation.Cameras;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Settings
{
	public sealed class UiPreferences : IDisposable
	{
		public const string ReducedMotionClass = "reduced-motion";

		private readonly GameSettings _settings;
		private readonly UIDocument _document;
		private readonly PanelSettings _original;
		private PanelSettings _scaled;

		public UiPreferences(GameSettings settings, UIDocument document)
		{
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_document = document ?? throw new ArgumentNullException(nameof(document));
			_original = document.panelSettings;
			_settings.PreferencesChanged += Apply;
			Apply();
		}

		public static Vector2Int ScaledReference(Vector2Int reference, float scale)
		{
			if (scale <= 0f)
			{
				throw new ArgumentOutOfRangeException(nameof(scale));
			}

			return new Vector2Int(Mathf.RoundToInt(reference.x / scale), Mathf.RoundToInt(reference.y / scale));
		}

		public void Apply()
		{
			if (_document == null)
			{
				return;
			}

			ApplyScale();
			_document.rootVisualElement?.EnableInClassList(ReducedMotionClass, _settings.ReducedMotion);

			PrototypeCameraController rig = UnityEngine.Object.FindAnyObjectByType<PrototypeCameraController>();

			if (rig != null)
			{
				rig.SmoothMotion = !_settings.ReducedMotion;
			}
		}

		public void Dispose()
		{
			_settings.PreferencesChanged -= Apply;

			if (_document != null && _scaled != null && _document.panelSettings == _scaled)
			{
				_document.panelSettings = _original;
			}

			if (_scaled != null)
			{
				UnityEngine.Object.Destroy(_scaled);
				_scaled = null;
			}
		}

		private void ApplyScale()
		{
			if (_original == null)
			{
				return;
			}

			if (Mathf.Approximately(_settings.UiScale, 1f))
			{
				if (_document.panelSettings != _original)
				{
					_document.panelSettings = _original;
				}

				return;
			}

			if (_scaled == null)
			{
				_scaled = UnityEngine.Object.Instantiate(_original);
				_scaled.name = _original.name + " (scaled)";
			}

			if (_original.scaleMode == PanelScaleMode.ScaleWithScreenSize)
			{
				_scaled.referenceResolution = ScaledReference(_original.referenceResolution, _settings.UiScale);
			}
			else
			{
				_scaled.scale = _original.scale * _settings.UiScale;
			}

			if (_document.panelSettings != _scaled)
			{
				_document.panelSettings = _scaled;
			}
		}
	}
}
