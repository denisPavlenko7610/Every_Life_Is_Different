using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class NeedRing : VisualElement
	{
		private const float StartDegrees = -90f;
		private const float FullCircleDegrees = 360f;
		private const float DefaultLineShare = 0.12f;
		private const float InsetShare = 0.05f;
		private static readonly CustomStyleProperty<Color> RingColorProperty = new CustomStyleProperty<Color>("--ring-color");
		private static readonly CustomStyleProperty<Color> TrackColorProperty = new CustomStyleProperty<Color>("--ring-track-color");
		private static readonly CustomStyleProperty<float> LineShareProperty = new CustomStyleProperty<float>("--ring-line-share");

		private Color _ringColor = Color.white;
		private Color _trackColor = Color.clear;
		private float _lineShare = DefaultLineShare;
		private float _share;

		public NeedRing()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
		}

		public float Share
		{
			get => _share;
			set
			{
				float share = Mathf.Clamp01(value);

				if (Mathf.Approximately(share, _share))
				{
					return;
				}

				_share = share;
				MarkDirtyRepaint();
			}
		}

		private void OnStyleResolved(CustomStyleResolvedEvent evt)
		{
			if (evt.customStyle.TryGetValue(RingColorProperty, out Color ringColor))
			{
				_ringColor = ringColor;
			}

			if (evt.customStyle.TryGetValue(TrackColorProperty, out Color trackColor))
			{
				_trackColor = trackColor;
			}

			if (evt.customStyle.TryGetValue(LineShareProperty, out float lineShare))
			{
				_lineShare = lineShare;
			}

			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect area = contentRect;
			float size = Mathf.Min(area.width, area.height);

			if (size <= 0f)
			{
				return;
			}

			float lineWidth = size * _lineShare;
			float radius = size * (0.5f - InsetShare) - lineWidth * 0.5f;
			Painter2D painter = context.painter2D;
			painter.lineWidth = lineWidth;
			painter.lineCap = LineCap.Round;
			DrawArc(painter, area.center, radius, 1f, _trackColor);

			if (_share > 0f)
			{
				DrawArc(painter, area.center, radius, _share, _ringColor);
			}
		}

		private static void DrawArc(Painter2D painter, Vector2 center, float radius, float share, Color color)
		{
			painter.strokeColor = color;
			painter.BeginPath();
			painter.Arc(center, radius, StartDegrees, StartDegrees + FullCircleDegrees * share);
			painter.Stroke();
		}
	}
}
