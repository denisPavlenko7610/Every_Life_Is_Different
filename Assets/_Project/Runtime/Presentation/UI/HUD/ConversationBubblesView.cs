using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ConversationBubblesView : IStartable, ILateTickable, IDisposable
	{
		public const string BubbleClass = "speech-bubble";

		private const string LayerName = "overlay-layer";
		private const string HiddenClass = "hidden";
		private const string TailClass = "speech-bubble__tail";
		private const string GlyphClass = "speech-bubble__glyph";
		private const string TopicPrefix = "speech-bubble--";
		private const string RefusedTopic = "refuse";
		private const float LiftMeters = 0.42f;
		private const double RefusalSeconds = 2.5d;

		private readonly UIDocument _document;
		private readonly GameSession _session;
		private readonly NavMeshTravelRouteProvider _actors;
		private readonly WorldPanelProjector _projector = new WorldPanelProjector();
		private readonly PrototypeCameraController _camera;
		private readonly Dictionary<string, Bubble> _bubbles = new Dictionary<string, Bubble>(StringComparer.Ordinal);
		private readonly Dictionary<string, double> _refusedUntil = new Dictionary<string, double>(StringComparer.Ordinal);
		private VisualElement _layer;

		public ConversationBubblesView(UIDocument document, GameSession session, NavMeshTravelRouteProvider actors, PrototypeCameraController camera)
		{
			_document = document;
			_session = session;
			_actors = actors;
			_camera = camera;
		}

		public void Start()
		{
			_projector.Root = _document.rootVisualElement;
			_layer = _document.rootVisualElement.Q(LayerName);
			_session.Actions.SocialActionResolved += OnResolved;
		}

		public void LateTick()
		{
			if (_session.IsDisposed || _layer == null)
			{
				return;
			}

			_projector.Camera = _camera.ViewCamera;

			foreach (Character character in _session.Characters.All)
			{
				Refresh(character);
			}
		}

		public void Dispose()
		{
			_session.Actions.SocialActionResolved -= OnResolved;

			foreach (Bubble bubble in _bubbles.Values)
			{
				bubble.Root.RemoveFromHierarchy();
			}

			_bubbles.Clear();
		}

		private void OnResolved(SocialActionResult result)
		{
			if (ConversationRules.IsRefusedBy(result, result.TargetActorIds[0]))
			{
				_refusedUntil[result.TargetActorIds[0]] = Time.timeAsDouble + RefusalSeconds;
			}
		}

		private void Refresh(Character character)
		{
			string topic = TopicOf(character);
			_bubbles.TryGetValue(character.Id, out Bubble bubble);

			if (topic == null || !_actors.TryGetActor(character.Id, out CharacterMover mover))
			{
				bubble?.Root.AddToClassList(HiddenClass);

				return;
			}

			if (bubble == null || bubble.Actor != mover.transform)
			{
				bubble?.Root.RemoveFromHierarchy();
				bubble = new Bubble(mover.transform);
				_bubbles[character.Id] = bubble;
				_layer.Add(bubble.Root);
			}

			if (!_projector.TryProject(bubble.Head.position + Vector3.up * LiftMeters, out Vector2 anchor))
			{
				bubble.Root.AddToClassList(HiddenClass);

				return;
			}

			bubble.Show(topic);
			bubble.Root.style.left = anchor.x;
			bubble.Root.style.top = anchor.y;
		}

		private string TopicOf(Character character)
		{
			if (_refusedUntil.TryGetValue(character.Id, out double until) && Time.timeAsDouble < until)
			{
				return RefusedTopic;
			}

			ActionExecution conversation = _session.Actions.ConversationOf(character.Id);

			if (conversation == null || ConversationRules.SpeakerOf(conversation) != character.Id)
			{
				return null;
			}

			return ConversationRules.MentionsNeed(conversation)
				? ConversationRules.LowestNeed(character.Needs).ToString().ToLowerInvariant()
				: conversation.Command.ActionId;
		}

		private sealed class Bubble
		{
			private string _topic;

			public Bubble(Transform actor)
			{
				Actor = actor;
				Head = CharacterBones.FindHead(actor);
				Root = new VisualElement { pickingMode = PickingMode.Ignore };
				Root.AddToClassList(BubbleClass);
				VisualElement tail = new VisualElement { pickingMode = PickingMode.Ignore };
				tail.AddToClassList(TailClass);
				Root.Add(tail);
				VisualElement glyph = new VisualElement { pickingMode = PickingMode.Ignore };
				glyph.AddToClassList(GlyphClass);
				Root.Add(glyph);
			}

			public Transform Actor { get; }

			public Transform Head { get; }

			public VisualElement Root { get; }

			public void Show(string topic)
			{
				Root.RemoveFromClassList(HiddenClass);

				if (_topic == topic)
				{
					return;
				}

				if (_topic != null)
				{
					Root.RemoveFromClassList(TopicPrefix + _topic);
				}

				_topic = topic;
				Root.AddToClassList(TopicPrefix + topic);
			}
		}
	}
}
