using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Vfx
{
	[Flags]
	public enum ActionVfxCue
	{
		None = 0,
		Steam = 1,
		Water = 2,
		Dust = 4
	}

	[DisallowMultipleComponent]
	public sealed class ActionVfxPresenter : MonoBehaviour
	{
		private const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
		private const string FoodActionAccentId = FoodActionHandler.PrepareFoodActionId;
		private const float HighlightLifetime = 3600f;

		private readonly Dictionary<string, List<ParticleSystem>> _actionEffects = new Dictionary<string, List<ParticleSystem>>(StringComparer.Ordinal);
		private readonly List<ParticleSystem> _transientEffects = new List<ParticleSystem>();
		private GameSession _session;
		private InteractionPointRegistry _points;
		private GameSettings _settings;
		private ParticleSystem _highlight;
		private Transform _highlightTarget;
		private Material _particleMaterial;
		private bool _started;
		private bool _restorePending;
		private bool? _paused;

#if UNITY_EDITOR
		public int ActiveActionEffectCount => _actionEffects.Count;

		public ParticleSystem CurrentHighlight => _highlight;

		public int ActiveParticleSystemCount
		{
			get
			{
				int count = _transientEffects.Count + (_highlight == null ? 0 : 1);

				foreach (List<ParticleSystem> systems in _actionEffects.Values)
				{
					count += systems.Count;
				}

				return count;
			}
		}
#endif

		[Inject]
		public void Construct(GameSession session, InteractionPointRegistry points, GameSettings settings)
		{
			Unsubscribe();
			ClearAllEffects();
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_points = points ?? throw new ArgumentNullException(nameof(points));
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));

			if (_started && isActiveAndEnabled)
			{
				Subscribe();
				_restorePending = true;
			}
		}

		public static ActionVfxCue CuesForAction(string actionId)
		{
			if (FoodActionHandler.IsRecipePreparationActionId(actionId))
			{
				return ActionVfxCue.Steam;
			}

			return actionId switch
			{
				"shower" => ActionVfxCue.Steam | ActionVfxCue.Water,
				"wash_hands" or "wash_dishes" => ActionVfxCue.Water,
				"clean" or "clean_bathroom" or "clean_fridge" => ActionVfxCue.Dust,
				_ => ActionVfxCue.None
			};
		}

		public bool StartLoop(string ownerId, ActionVfxCue cues, Vector3 position)
		{
			if (string.IsNullOrWhiteSpace(ownerId))
			{
				throw new ArgumentException("VFX owner id must not be empty.", nameof(ownerId));
			}

			const ActionVfxCue knownCues = ActionVfxCue.Steam | ActionVfxCue.Water | ActionVfxCue.Dust;

			if ((cues & ~knownCues) != 0)
			{
				throw new ArgumentOutOfRangeException(nameof(cues), cues, "Unknown action VFX cue.");
			}

			StopActionEffect(ownerId);

			if (cues == ActionVfxCue.None || _settings == null || _settings.ReducedMotion || IsPaused)
			{
				return false;
			}

			List<ParticleSystem> systems = new List<ParticleSystem>(3);

			if ((cues & ActionVfxCue.Steam) != 0)
			{
				AddLoopEffect(systems, ParticleKind.Steam, position + Vector3.up * 0.7f);
			}

			if ((cues & ActionVfxCue.Water) != 0)
			{
				AddLoopEffect(systems, ParticleKind.Water, position + Vector3.up * 1.1f);
			}

			if ((cues & ActionVfxCue.Dust) != 0)
			{
				AddLoopEffect(systems, ParticleKind.Dust, position + Vector3.up * 0.15f);
			}

			if (systems.Count == 0)
			{
				return false;
			}

			_actionEffects.Add(ownerId, systems);

			return true;
		}

		public bool StopActionEffect(string ownerId)
		{
			if (string.IsNullOrWhiteSpace(ownerId) || !_actionEffects.TryGetValue(ownerId, out List<ParticleSystem> systems))
			{
				return false;
			}

			_actionEffects.Remove(ownerId);

			foreach (ParticleSystem system in systems)
			{
				DestroyEffect(system);
			}

			return true;
		}

		public void ShowHighlight(InteractionPoint point)
		{
			ClearHighlightVisual();
			_highlightTarget = point == null ? null : point.transform;

			if (_highlightTarget != null && _settings != null && !_settings.ReducedMotion && !IsPaused)
			{
				CreateHighlightVisual();
			}
		}

		public void ClearHighlight()
		{
			ClearHighlightVisual();
			_highlightTarget = null;
		}

		public void Refresh()
		{
			RestoreActiveEffects();
		}

		private void Start()
		{
			_started = true;
			Subscribe();
			_restorePending = true;
		}

		private void OnEnable()
		{
			if (_started)
			{
				Subscribe();
				_restorePending = true;
			}
		}

		private void OnDisable()
		{
			Unsubscribe();
			ClearAllEffects();
		}

		private void Update()
		{
			if (_session != null && !_session.IsDisposed)
			{
				bool paused = _session.Clock.IsPaused;

				if (_paused != paused)
				{
					_paused = paused;

					if (paused)
					{
						ClearActionEffects();
						ClearTransientEffects();
						ClearHighlightVisual();
					}
					else
					{
						_restorePending = true;
					}
				}
			}

			if (_restorePending && !IsPaused)
			{
				_restorePending = false;
				RestoreActiveEffects();

				if (_highlightTarget != null && _settings != null && !_settings.ReducedMotion)
				{
					CreateHighlightVisual();
				}
			}

			if (_highlight != null && _highlightTarget == null)
			{
				ClearHighlight();
			}

			RemoveFinishedTransientEffects();
		}

		private void OnDestroy()
		{
			Unsubscribe();
			ClearAllEffects();

			if (_particleMaterial != null)
			{
				Destroy(_particleMaterial);
				_particleMaterial = null;
			}
		}

		private void Subscribe()
		{
			if (_session == null || _settings == null)
			{
				return;
			}

			_session.Actions.ExecutionChanged -= OnExecutionChanged;
			_session.Actions.ExecutionChanged += OnExecutionChanged;
			_settings.PreferencesChanged -= OnPreferencesChanged;
			_settings.PreferencesChanged += OnPreferencesChanged;
		}

		private void Unsubscribe()
		{
			if (_session != null)
			{
				_session.Actions.ExecutionChanged -= OnExecutionChanged;
			}

			if (_settings != null)
			{
				_settings.PreferencesChanged -= OnPreferencesChanged;
			}
		}

		private void OnPreferencesChanged()
		{
			if (_settings.ReducedMotion)
			{
				ClearActionEffects();
				ClearTransientEffects();
				ClearHighlightVisual();

				return;
			}

			RestoreActiveEffects();

			if (_highlightTarget != null)
			{
				CreateHighlightVisual();
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution == null)
			{
				return;
			}

			if (execution.Stage == ActionStage.Perform)
			{
				StartActionEffect(execution);

				return;
			}

			if (execution.Stage != ActionStage.Finished)
			{
				return;
			}

			StopActionEffect(execution.ExecutionId);

			if (execution.Outcome != ActionOutcome.Completed || _settings == null || _settings.ReducedMotion
				|| !_points.TryGet(execution.Command.TargetId, execution.Command.SlotId, out InteractionPoint point))
			{
				return;
			}

			if (execution.Command.ActionId == FoodActionHandler.EatActionId)
			{
				SpawnPattern("VFX.Emotion", point.transform.position + Vector3.up * 1.4f, HeartPoints(),
					new Color(0.96f, 0.52f, 0.57f, 1f), 0.045f, 1.1f);
			}

			if (execution.Command.ActionId == FoodActionAccentId)
			{
				SpawnPattern("VFX.SuccessAccent", point.transform.position + Vector3.up * 1f, StarPoints(),
					new Color(0.98f, 0.86f, 0.55f, 0.92f), 0.055f, 0.75f);
			}
		}

		private void StartActionEffect(ActionExecution execution)
		{
			if (_settings == null || _settings.ReducedMotion || _actionEffects.ContainsKey(execution.ExecutionId)
				|| !_points.TryGet(execution.Command.TargetId, execution.Command.SlotId, out InteractionPoint point))
			{
				return;
			}

			StartLoop(execution.ExecutionId, CuesForAction(execution.Command.ActionId), point.transform.position);
		}

		private void RestoreActiveEffects()
		{
			if (_session == null || _session.IsDisposed || _settings == null || _settings.ReducedMotion || IsPaused)
			{
				return;
			}

			foreach (Character character in _session.Characters.All)
			{
				ActionExecution execution = _session.Actions.CurrentOf(character.Id);

				if (execution != null && execution.Stage == ActionStage.Perform)
				{
					StartActionEffect(execution);
				}
			}
		}

		private void AddLoopEffect(List<ParticleSystem> systems, ParticleKind kind, Vector3 position)
		{
			ParticleSystem system = CreateParticleSystem("VFX." + kind, position, true, ParticleSystemSimulationSpace.World);

			if (system == null)
			{
				return;
			}

			ConfigureLoop(system, kind);
			system.Play();
			systems.Add(system);
		}

		private void ConfigureLoop(ParticleSystem system, ParticleKind kind)
		{
			ParticleSystem.MainModule main = system.main;
			ParticleSystem.EmissionModule emission = system.emission;
			ParticleSystem.ShapeModule shape = system.shape;
			main.duration = 4f;
			main.loop = true;
			main.maxParticles = kind == ParticleKind.Water ? 36 : 24;
			shape.enabled = true;
			emission.enabled = true;

			switch (kind)
			{
				case ParticleKind.Steam:
					main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
					main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
					main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
					main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.94f, 0.97f, 1f, 0.48f));
					main.gravityModifier = -0.08f;
					shape.shapeType = ParticleSystemShapeType.Cone;
					shape.angle = 12f;
					shape.radius = 0.12f;
					emission.rateOverTime = new ParticleSystem.MinMaxCurve(3f);
					system.transform.rotation = Quaternion.LookRotation(Vector3.up);
					break;
				case ParticleKind.Water:
					main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
					main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
					main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
					main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.84f, 1f, 0.72f));
					main.gravityModifier = 0.65f;
					shape.shapeType = ParticleSystemShapeType.Cone;
					shape.angle = 18f;
					shape.radius = 0.2f;
					emission.rateOverTime = new ParticleSystem.MinMaxCurve(9f);
					system.transform.rotation = Quaternion.LookRotation(Vector3.down);
					break;
				case ParticleKind.Dust:
					main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
					main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
					main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
					main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.77f, 0.67f, 0.53f, 0.32f));
					main.gravityModifier = 0.02f;
					shape.shapeType = ParticleSystemShapeType.Sphere;
					shape.radius = 0.32f;
					emission.rateOverTime = new ParticleSystem.MinMaxCurve(4f);
					break;
			}
		}

		private void CreateHighlightVisual()
		{
			if (_highlight != null || _highlightTarget == null || _settings == null || _settings.ReducedMotion || IsPaused)
			{
				return;
			}

			_highlight = CreateParticleSystem("VFX.TargetHighlight", Vector3.zero, false, ParticleSystemSimulationSpace.Local, _highlightTarget);

			if (_highlight == null)
			{
				return;
			}

			ParticleSystem.MainModule main = _highlight.main;
			ParticleSystem.EmissionModule emission = _highlight.emission;
			main.maxParticles = 24;
			main.startLifetime = HighlightLifetime;
			main.startSpeed = 0f;
			main.startSize = 0.055f;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.58f, 0.84f, 0.96f, 0.9f));
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			emission.rateOverTime = 0f;
			ColorOverLifetime(_highlight, new Color(0.58f, 0.84f, 0.96f, 0.9f));

			ParticleSystem.Particle[] particles = new ParticleSystem.Particle[20];

			for (int index = 0; index < particles.Length; index++)
			{
				float angle = index * Mathf.PI * 2f / particles.Length;
				particles[index] = CreateParticle(new Vector3(Mathf.Cos(angle) * 0.48f, 0f, Mathf.Sin(angle) * 0.48f),
					new Color(0.58f, 0.84f, 0.96f, 0.9f), 0.055f, HighlightLifetime, Vector3.zero);
			}

			_highlight.Play();
			_highlight.SetParticles(particles, particles.Length);
		}

		private void SpawnPattern(string objectName, Vector3 position, Vector3[] positions, Color color, float size, float lifetime)
		{
			ParticleSystem system = CreateParticleSystem(objectName, position, false, ParticleSystemSimulationSpace.Local);

			if (system == null)
			{
				return;
			}

			ParticleSystem.MainModule main = system.main;
			ParticleSystem.EmissionModule emission = system.emission;
			main.maxParticles = positions.Length;
			main.loop = false;
			main.startLifetime = lifetime;
			main.startSpeed = 0f;
			main.startSize = size;
			main.startColor = new ParticleSystem.MinMaxGradient(color);
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			emission.rateOverTime = 0f;
			ColorOverLifetime(system, color);

			ParticleSystem.Particle[] particles = new ParticleSystem.Particle[positions.Length];

			for (int index = 0; index < positions.Length; index++)
			{
				particles[index] = CreateParticle(positions[index], color, size, lifetime, Vector3.up * 0.08f);
			}

			system.Play();
			system.SetParticles(particles, particles.Length);
			_transientEffects.Add(system);

			}

		private ParticleSystem CreateParticleSystem(
			string objectName,
			Vector3 position,
			bool looping,
			ParticleSystemSimulationSpace simulationSpace,
			Transform parent = null)
		{
			if (ParticleMaterial() == null)
			{
				return null;
			}

			GameObject effectObject = new GameObject(objectName);
			effectObject.transform.SetParent(parent == null ? transform : parent, false);
			effectObject.transform.localPosition = parent == null ? position : Vector3.up * 0.025f;
			ParticleSystem system = effectObject.AddComponent<ParticleSystem>();
			system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = system.main;
			main.playOnAwake = false;
			main.loop = looping;
			main.simulationSpace = simulationSpace;
			ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
			renderer.sharedMaterial = _particleMaterial;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;

			return system;
		}

		private Material ParticleMaterial()
		{
			if (_particleMaterial != null)
			{
				return _particleMaterial;
			}

			Shader shader = Shader.Find(ParticleShaderName);

			if (shader == null)
			{
				return null;
			}

			_particleMaterial = new Material(shader);
			_particleMaterial.SetColor("_BaseColor", Color.white);
			_particleMaterial.renderQueue = (int)RenderQueue.Transparent;

			return _particleMaterial;
		}

		private void ColorOverLifetime(ParticleSystem system, Color color)
		{
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = new ParticleSystem.MinMaxGradient(FadeGradient(color));
		}

		private static Gradient FadeGradient(Color color)
		{
			Gradient gradient = new Gradient();
			gradient.SetKeys(
				new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
				new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });

			return gradient;
		}

		private static ParticleSystem.Particle CreateParticle(Vector3 position, Color color, float size, float lifetime, Vector3 velocity)
		{
			return new ParticleSystem.Particle
			{
				position = position,
				startColor = color,
				startSize = size,
				startLifetime = lifetime,
				remainingLifetime = lifetime,
				velocity = velocity
			};
		}

		private static Vector3[] HeartPoints()
		{
			Vector3[] points = new Vector3[24];

			for (int index = 0; index < points.Length; index++)
			{
				float angle = index * Mathf.PI * 2f / points.Length;
				float sine = Mathf.Sin(angle);
				float x = 16f * sine * sine * sine;
				float y = 13f * Mathf.Cos(angle) - 5f * Mathf.Cos(2f * angle) - 2f * Mathf.Cos(3f * angle) - Mathf.Cos(4f * angle);
				points[index] = new Vector3(x, y, 0f) * 0.025f;
			}

			return points;
		}

		private static Vector3[] StarPoints()
		{
			Vector3[] points = new Vector3[12];

			for (int index = 0; index < points.Length; index++)
			{
				float angle = index * Mathf.PI * 2f / points.Length;
				float radius = index % 2 == 0 ? 0.34f : 0.19f;
				points[index] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
			}

			return points;
		}

		private void RemoveFinishedTransientEffects()
		{
			for (int index = _transientEffects.Count - 1; index >= 0; index--)
			{
				ParticleSystem system = _transientEffects[index];

				if (system != null && system.IsAlive(true))
				{
					continue;
				}

				if (system != null)
				{
					Destroy(system.gameObject);
				}

				_transientEffects.RemoveAt(index);
			}
		}

		private void ClearActionEffects()
		{
			foreach (List<ParticleSystem> systems in _actionEffects.Values)
			{
				foreach (ParticleSystem system in systems)
				{
					DestroyEffect(system);
				}
			}

			_actionEffects.Clear();
		}

		private void ClearTransientEffects()
		{
			foreach (ParticleSystem system in _transientEffects)
			{
				DestroyEffect(system);
			}

			_transientEffects.Clear();
		}

		private void ClearHighlightVisual()
		{
			DestroyEffect(_highlight);
			_highlight = null;
		}

		private void ClearAllEffects()
		{
			ClearActionEffects();
			ClearTransientEffects();
			ClearHighlightVisual();
			_highlightTarget = null;
		}

		private void DestroyEffect(ParticleSystem system)
		{
			if (system == null)
			{
				return;
			}

			system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			Destroy(system.gameObject);
		}

		private bool IsPaused => _paused == true || (_session != null && !_session.IsDisposed && _session.Clock.IsPaused);

		private enum ParticleKind
		{
			Steam,
			Water,
			Dust
		}
	}
}