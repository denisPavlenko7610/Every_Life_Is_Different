using System;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ActorPortrait : IDisposable
	{
		private const string StageName = "HudPortraitStage";
		private const string HiddenClass = "hidden";
		private const int TextureSize = 512;
		private const int DepthBits = 24;
		private const int AntiAliasing = 4;
		private const float RenderInterval = 1f / 20f;
		private const float FieldOfView = 24f;
		private const float CameraDistance = 1.45f;
		private const float CameraDrop = 0.02f;
		private const float FarClip = 6f;
		private const float NearClip = 0.1f;
		private const float FillLightIntensity = 2.2f;
		private const float FillLightRange = 6f;
		private static readonly Vector3 StagePosition = new Vector3(0f, -500f, 0f);
		private static readonly Vector3 CameraDirection = new Vector3(0.28f, 0f, 1f).normalized;
		private static readonly Vector3 FillLightOffset = new Vector3(-0.9f, 0.7f, 1.4f);
		private static readonly CustomStyleProperty<Material> OutlineMaterialProperty = new CustomStyleProperty<Material>("--portrait-outline-material");

		private readonly VisualElement _image;
		private readonly VisualElement _fallback;
		private Transform _actor;
		private GameObject _stage;
		private Transform _head;
		private Camera _camera;
		private RenderTexture _raw;
		private RenderTexture _outlined;
		private Material _outlineMaterial;
		private float _nextRender;

		public ActorPortrait(VisualElement image, VisualElement fallback)
		{
			_image = image ?? throw new ArgumentNullException(nameof(image));
			_fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
			_image.RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
		}

		public bool IsVisible => _stage != null;

		public void Show(Transform actor)
		{
			if (_actor == actor && (actor == null || _stage != null))
			{
				return;
			}

			DestroyStage();
			_actor = actor;
			CharacterClipPlayer source = actor != null ? actor.GetComponentInChildren<CharacterClipPlayer>(true) : null;

			if (source != null)
			{
				CreateStage(source.gameObject);
			}

			_image.EnableInClassList(HiddenClass, _stage == null);
			_fallback.EnableInClassList(HiddenClass, _stage != null);
		}

		public void Tick(float now)
		{
			if (_stage == null || now < _nextRender || _image.panel == null || _image.resolvedStyle.display == DisplayStyle.None)
			{
				return;
			}

			_nextRender = now + RenderInterval;
			Vector3 target = _head.position - Vector3.up * CameraDrop;
			_camera.transform.position = target + CameraDirection * CameraDistance;
			_camera.transform.LookAt(target);
			_camera.Render();

			if (_outlineMaterial != null)
			{
				Graphics.Blit(_raw, _outlined, _outlineMaterial);
			}
			else
			{
				Graphics.Blit(_raw, _outlined);
			}

			_image.MarkDirtyRepaint();
		}

		public void Dispose()
		{
			_image.UnregisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
			_image.style.backgroundImage = StyleKeyword.Null;
			_image.AddToClassList(HiddenClass);
			_fallback.RemoveFromClassList(HiddenClass);
			DestroyStage();
			_actor = null;
		}

		private void OnStyleResolved(CustomStyleResolvedEvent evt)
		{
			if (evt.customStyle.TryGetValue(OutlineMaterialProperty, out Material material))
			{
				_outlineMaterial = material;
			}
		}

		private void CreateStage(GameObject source)
		{
			_stage = new GameObject(StageName);
			_stage.transform.position = StagePosition;
			GameObject copy = UnityEngine.Object.Instantiate(source, _stage.transform);
			copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

			foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
			{
				renderer.enabled = true;
			}

			_head = CharacterBones.FindHead(copy.transform);
			GameObject lightObject = new GameObject("Fill");
			lightObject.transform.SetParent(_head, false);
			lightObject.transform.position = _head.position + FillLightOffset;
			Light fill = lightObject.AddComponent<Light>();
			fill.type = LightType.Point;
			fill.range = FillLightRange;
			fill.intensity = FillLightIntensity;
			_raw = new RenderTexture(TextureSize, TextureSize, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = AntiAliasing };
			_outlined = new RenderTexture(TextureSize, TextureSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			GameObject cameraObject = new GameObject("Camera");
			cameraObject.transform.SetParent(_stage.transform, false);
			_camera = cameraObject.AddComponent<Camera>();
			_camera.enabled = false;
			_camera.fieldOfView = FieldOfView;
			_camera.nearClipPlane = NearClip;
			_camera.farClipPlane = FarClip;
			_camera.clearFlags = CameraClearFlags.SolidColor;
			_camera.backgroundColor = Color.clear;
			_camera.allowHDR = false;
			_camera.targetTexture = _raw;
			_image.style.backgroundImage = Background.FromRenderTexture(_outlined);
			_nextRender = 0f;
		}

		private void DestroyStage()
		{
			if (_stage != null)
			{
				_camera.targetTexture = null;
				UnityEngine.Object.Destroy(_stage);
			}

			ReleaseTexture(_raw);
			ReleaseTexture(_outlined);
			_stage = null;
			_camera = null;
			_head = null;
			_raw = null;
			_outlined = null;
		}

		private static void ReleaseTexture(RenderTexture texture)
		{
			if (texture != null)
			{
				texture.Release();
				UnityEngine.Object.Destroy(texture);
			}
		}
	}
}
