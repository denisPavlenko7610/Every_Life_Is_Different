using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ActorCrystal : IDisposable
	{
		private const string ObjectName = "ActorCrystal";
		private const string GlowName = "Glow";
		private const string ColorPropertyPrefix = "--crystal-";
		private const float SpinDegreesPerSecond = 80f;
		private const float RestYawDegrees = 28f;
		private const float LeanDegrees = 9f;
		private const float MoonSwayDegrees = 32f;
		private const float MoonSwaySpeed = 1.2f;
		private const float BobShare = 0.12f;
		private const float BobSpeed = 2.4f;
		private const float PulseShare = 0.09f;
		private const float PulseSpeed = 6.5f;
		private const float PyramidScale = 1.3f;
		private const float GlowScale = 5.2f;
		private const float GlowDepth = 1.4f;
		private const float GlowBreath = 0.08f;
		private const float ChangeSeconds = 0.16f;
		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
		private static readonly CustomStyleProperty<Material> MaterialProperty = new CustomStyleProperty<Material>("--crystal-material");
		private static readonly CustomStyleProperty<Material> GlowMaterialProperty = new CustomStyleProperty<Material>("--crystal-glow-material");
		private static readonly ActorMarkerState[] States = (ActorMarkerState[])Enum.GetValues(typeof(ActorMarkerState));

		private readonly GameObject _object;
		private readonly MeshFilter _filter;
		private readonly MeshRenderer _renderer;
		private readonly GameObject _glow;
		private readonly MeshRenderer _glowRenderer;
		private readonly Mesh _glowMesh;
		private readonly VisualElement _styleSource;
		private readonly Mesh[] _meshes = new Mesh[States.Length];
		private readonly Color[] _colors = new Color[States.Length];
		private Material _material;
		private Material _glowMaterial;
		private ActorMarkerState _shown;
		private float _presence;

		public ActorCrystal(VisualElement styleSource)
		{
			_styleSource = styleSource ?? throw new ArgumentNullException(nameof(styleSource));
			_object = new GameObject(ObjectName);
			_glow = new GameObject(ObjectName + GlowName);
			_glowMesh = BuildGlowQuad();
			_glow.AddComponent<MeshFilter>().sharedMesh = _glowMesh;
			_glowRenderer = _glow.AddComponent<MeshRenderer>();
			_glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
			_glowRenderer.receiveShadows = false;
			_glowRenderer.enabled = false;
			_filter = _object.AddComponent<MeshFilter>();
			_renderer = _object.AddComponent<MeshRenderer>();
			_renderer.shadowCastingMode = ShadowCastingMode.Off;
			_renderer.receiveShadows = false;
			_renderer.enabled = false;
			_styleSource.RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
			ReadStyle(_styleSource.customStyle);
		}

		public ActorMarkerState State { get; private set; }

		public bool IsVisible => IsAlive && _renderer.enabled;

		public Vector3 Position => _object.transform.position;

		public Quaternion Rotation => _object.transform.rotation;

		private bool IsAlive => _renderer != null && _glowRenderer != null;

		public void Hide()
		{
			if (!IsAlive)
			{
				return;
			}

			if (_renderer != null)
			{
				_renderer.enabled = false;
			}

			if (_glowRenderer != null)
			{
				_glowRenderer.enabled = false;
			}

			_presence = 0f;
		}

		public void Show(ActorMarkerState state, Vector3 position, Quaternion viewRotation, float radius, float time, float deltaTime, bool reducedMotion)
		{
			State = state;

			if (!IsAlive || _material == null)
			{
				return;
			}

			if (_shown != state && (reducedMotion || _presence <= 0f))
			{
				_shown = state;
				_presence = 0f;
			}

			float direction = _shown == state ? 1f : -1f;
			_presence = reducedMotion ? 1f : Mathf.Clamp01(_presence + direction * deltaTime / ChangeSeconds);
			bool pulses = _shown == ActorMarkerState.Critical && !reducedMotion;
			float pulse = pulses ? 1f + Mathf.Sin(time * PulseSpeed) * PulseShare : 1f;
			float bob = reducedMotion ? 0f : Mathf.Sin(time * BobSpeed) * BobShare * radius;
			float shapeScale = _shown == ActorMarkerState.Warning ? PyramidScale : 1f;
			Transform transform = _object.transform;
			transform.position = position + Vector3.up * bob;
			transform.rotation = RotationOf(_shown, viewRotation, time, reducedMotion);
			transform.localScale = Vector3.one * (radius * shapeScale * pulse * Mathf.SmoothStep(0f, 1f, _presence));
			_filter.sharedMesh = MeshOf(_shown);
			_material.SetColor(BaseColorId, _colors[(int)_shown]);
			_renderer.enabled = true;
			ShowGlow(viewRotation, radius * pulse, bob);
		}

		public void Dispose()
		{
			_styleSource.UnregisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);

			foreach (Mesh mesh in _meshes)
			{
				Release(mesh);
			}

			Release(_material);
			Release(_glowMaterial);
			Release(_glowMesh);
			Release(_glow);
			Release(_object);
		}

		private static Quaternion RotationOf(ActorMarkerState state, Quaternion viewRotation, float time, bool reducedMotion)
		{
			if (state == ActorMarkerState.Asleep)
			{
				float sway = reducedMotion ? 0f : Mathf.Sin(time * MoonSwaySpeed) * MoonSwayDegrees;

				return viewRotation * Quaternion.Euler(0f, sway, 0f);
			}

			float yaw = reducedMotion ? RestYawDegrees : Mathf.Repeat(time * SpinDegreesPerSecond, 360f);

			return Quaternion.Euler(LeanDegrees, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);
		}

		private void ShowGlow(Quaternion viewRotation, float radius, float bob)
		{
			if (_glowMaterial == null)
			{
				return;
			}

			float breath = 1f + bob / radius * GlowBreath;
			Transform transform = _glow.transform;
			transform.position = Position + viewRotation * Vector3.forward * (radius * GlowDepth);
			transform.rotation = viewRotation;
			transform.localScale = Vector3.one * (radius * GlowScale * breath * _presence);
			_glowMaterial.SetColor(BaseColorId, _colors[(int)_shown]);
			_glowRenderer.enabled = true;
		}

		private static Mesh BuildGlowQuad()
		{
			Mesh mesh = new Mesh { name = ObjectName + GlowName, hideFlags = HideFlags.HideAndDontSave };
			mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
			mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
			mesh.RecalculateBounds();

			return mesh;
		}

		private Mesh MeshOf(ActorMarkerState state)
		{
			int index = (int)state;

			if (_meshes[index] == null)
			{
				_meshes[index] = ActorCrystalShapes.Build(state);
			}

			return _meshes[index];
		}

		private void OnStyleResolved(CustomStyleResolvedEvent evt)
		{
			ReadStyle(evt.customStyle);
		}

		private void ReadStyle(ICustomStyle style)
		{
			if (_material == null && style.TryGetValue(MaterialProperty, out Material source) && source != null)
			{
				_material = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
				_renderer.sharedMaterial = _material;
			}

			if (_glowMaterial == null && style.TryGetValue(GlowMaterialProperty, out Material glowSource) && glowSource != null)
			{
				_glowMaterial = new Material(glowSource) { hideFlags = HideFlags.HideAndDontSave };
				_glowRenderer.sharedMaterial = _glowMaterial;
			}

			foreach (ActorMarkerState state in States)
			{
				CustomStyleProperty<Color> property = new CustomStyleProperty<Color>(ColorPropertyPrefix + state.ToString().ToLowerInvariant());

				if (style.TryGetValue(property, out Color color))
				{
					_colors[(int)state] = color;
				}
			}
		}

		private static void Release(Object item)
		{
			if (item != null)
			{
				Object.Destroy(item);
			}
		}
	}
}
