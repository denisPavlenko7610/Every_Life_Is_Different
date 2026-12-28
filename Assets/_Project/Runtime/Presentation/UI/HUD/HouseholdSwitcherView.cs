using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class HouseholdSwitcherView : IStartable, ITickable, IDisposable
	{
		public const string ContainerName = "household-switcher";
		public const string MemberClass = "household-switcher__member";
		public const string SelectedClass = "household-switcher__member--selected";

		private const string HiddenClass = "hidden";
		private const string HouseholdClass = "hud-household";
		private const string ButtonClass = "button";
		private const string ArrivingClass = "household-switcher__member--arriving";
		private const string WarningClass = "household-switcher__member--warning";
		private const string CriticalClass = "household-switcher__member--critical";
		private const string FaceClass = "household-switcher__face";
		private const string WarningMarker = "!";
		private const string CriticalMarker = "!!";
		private const string ControlKey = "hud.control_character";
		private const string NameArgument = "name";
		private const int MinimumMembers = 2;
		private const int FaceColors = 4;
		private const float FullNeedPoints = 100f;
		private const float ViewSearchSeconds = 0.5f;
		private const long ArrivalDelayMilliseconds = 30;

		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly GameSession _session;
		private readonly WorldInputContext _input;
		private readonly UiRouter _router;
		private readonly UiToolkitPointerBlocker _blocker;
		private readonly GameSettings _settings;
		private readonly List<Character> _members = new List<Character>();
		private readonly List<MemberCard> _cards = new List<MemberCard>();
		private VisualElement _root;
		private VisualElement _container;
		private PrototypeCameraController _camera;
		private int _shownCount = -1;
		private float _nextViewSearch;

		public HouseholdSwitcherView(UIDocument document, TextService text, GameSession session, WorldInputContext input, UiRouter router,
			UiToolkitPointerBlocker blocker, GameSettings settings)
		{
			_document = document ?? throw new ArgumentNullException(nameof(document));
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_input = input ?? throw new ArgumentNullException(nameof(input));
			_router = router ?? throw new ArgumentNullException(nameof(router));
			_blocker = blocker ?? throw new ArgumentNullException(nameof(blocker));
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
		}

		public void Start()
		{
			_root = _document.rootVisualElement.Q("hud-root");
			_container = _document.rootVisualElement.Q(ContainerName);

			if (_root == null || _container == null)
			{
				throw new InvalidOperationException("The HUD has no '" + ContainerName + "' element.");
			}

			_camera = UnityEngine.Object.FindAnyObjectByType<PrototypeCameraController>();
			_session.ControlledActorChanged += OnControlledActorChanged;
			_text.LanguageChanged += OnLanguageChanged;
			Rebuild();
		}

		public void Tick()
		{
			if (_container == null || _session.IsDisposed)
			{
				return;
			}

			if (_session.Characters.All.Count != _shownCount)
			{
				Rebuild();
			}

			if (_members.Count < MinimumMembers)
			{
				return;
			}

			_input.Sample();

			if (_input.NextMemberPressed && _router.Current == UiRoute.Live && !_blocker.IsKeyboardControlFocused)
			{
				Select(_members[NextIndex()].Id);
			}

			FindMissingViews();

			for (int index = 0; index < _cards.Count; index++)
			{
				RefreshCard(_cards[index], _members[index]);
			}
		}

		public void Dispose()
		{
			if (_container == null)
			{
				return;
			}

			_session.ControlledActorChanged -= OnControlledActorChanged;
			_text.LanguageChanged -= OnLanguageChanged;
			ClearCards();
			_root.RemoveFromClassList(HouseholdClass);
			_container = null;
		}

		private void Rebuild()
		{
			_shownCount = _session.Characters.All.Count;
			ClearCards();

			foreach (Character character in _session.Characters.All)
			{
				if (character.Control == CharacterControl.Player)
				{
					_members.Add(character);
				}
			}

			for (int index = 0; index < _members.Count; index++)
			{
				string actorId = _members[index].Id;
				MemberCard card = new MemberCard(actorId, index, () => Select(actorId));
				_container.Add(card.Button);
				_cards.Add(card);
			}

			bool isHousehold = _members.Count >= MinimumMembers;
			_container.EnableInClassList(HiddenClass, !isHousehold);
			_root.EnableInClassList(HouseholdClass, isHousehold);
			_nextViewSearch = 0f;
			RefreshTexts();
			RefreshSelection();
		}

		private void ClearCards()
		{
			foreach (MemberCard card in _cards)
			{
				card.Portrait.Dispose();
			}

			_container.Clear();
			_cards.Clear();
			_members.Clear();
		}

		private void Select(string actorId)
		{
			if (!_session.TryControl(actorId))
			{
				return;
			}

			CharacterState state = _session.Characters.Get(actorId).State;

			if (_camera != null && state.HasPosition)
			{
				_camera.FocusCharacter(new Vector3(state.Position.X, state.Position.Y, state.Position.Z));
			}
		}

		private int NextIndex()
		{
			int current = _members.FindIndex(member => member.Id == _session.ControlledActorId);

			return (current + 1) % _members.Count;
		}

		private void FindMissingViews()
		{
			if (Time.unscaledTime < _nextViewSearch)
			{
				return;
			}

			_nextViewSearch = Time.unscaledTime + ViewSearchSeconds;

			if (_cards.TrueForAll(card => card.View != null))
			{
				return;
			}

			foreach (CharacterView view in UnityEngine.Object.FindObjectsByType<CharacterView>())
			{
				MemberCard card = _cards.Find(candidate => candidate.ActorId == view.ActorId);

				if (card != null)
				{
					card.View = view.transform;
				}
			}
		}

		private void RefreshCard(MemberCard card, Character member)
		{
			if (card.View != null)
			{
				card.Portrait.Show(card.View);
				card.Portrait.Tick(Time.unscaledTime);
			}

			decimal lowest = decimal.MaxValue;
			NeedLevel level = NeedLevel.Normal;

			for (int index = 0; index < NeedKinds.Count; index++)
			{
				NeedKind need = (NeedKind)index;
				NeedLevel needLevel = member.Needs.LevelOf(need);
				lowest = Math.Min(lowest, member.Needs.PointsOf(need));
				level = needLevel > level ? needLevel : level;
			}

			card.Ring.Share = (float)lowest / FullNeedPoints;
			card.ShowLevel(level);
			string actionId = _session.Actions.CurrentOf(member.Id)?.Command.ActionId;
			ActionIcon.Show(card.Action, actionId);
			card.Action.EnableInClassList(HiddenClass, actionId == null);
		}

		private void OnControlledActorChanged(string actorId)
		{
			MemberCard arriving = _cards.Find(card => card.Button.ClassListContains(SelectedClass) && card.ActorId != actorId);
			RefreshSelection();
			RefreshTexts();

			if (arriving == null || _settings.ReducedMotion)
			{
				return;
			}

			Button button = arriving.Button;
			button.AddToClassList(ArrivingClass);
			button.schedule.Execute(() => button.RemoveFromClassList(ArrivingClass)).StartingIn(ArrivalDelayMilliseconds);
		}

		private void OnLanguageChanged(string language)
		{
			RefreshTexts();
		}

		private void RefreshTexts()
		{
			int next = _members.Count < MinimumMembers ? -1 : NextIndex();
			string key = _input.NextMemberKeyDisplayName;

			for (int index = 0; index < _members.Count; index++)
			{
				string name = ActorNames.DisplayName(_text, _members, _members[index]);
				string tooltip = _text.Format(ControlKey, new TextArguments().Text(NameArgument, name));
				_cards[index].Button.tooltip = index == next && !string.IsNullOrEmpty(key) ? tooltip + " (" + key + ")" : tooltip;
			}
		}

		private void RefreshSelection()
		{
			foreach (MemberCard card in _cards)
			{
				card.Button.EnableInClassList(SelectedClass, card.ActorId == _session.ControlledActorId);
			}
		}

		private sealed class MemberCard
		{
			private readonly Label _marker;
			private NeedLevel _shownLevel = NeedLevel.Normal;

			public MemberCard(string actorId, int index, Action selected)
			{
				ActorId = actorId;
				Button = new Button(selected) { name = "household-" + actorId };
				Button.AddToClassList(ButtonClass);
				Button.AddToClassList(MemberClass);
				Ring = new NeedRing { pickingMode = PickingMode.Ignore };
				Ring.AddToClassList("household-switcher__ring");
				VisualElement face = CreatePart(FaceClass);
				face.AddToClassList(FaceClass + "--" + (index % FaceColors).ToString(CultureInfo.InvariantCulture));
				VisualElement silhouette = CreatePart("household-switcher__silhouette");
				VisualElement image = CreatePart("household-switcher__image");
				image.AddToClassList(HiddenClass);
				face.Add(silhouette);
				face.Add(image);
				VisualElement actionHost = CreatePart("household-switcher__action");
				Action = ActionIcon.Create();
				Action.AddToClassList(HiddenClass);
				actionHost.Add(Action);
				_marker = new Label { pickingMode = PickingMode.Ignore };
				_marker.AddToClassList("household-switcher__marker");
				Button.Add(Ring);
				Button.Add(face);
				Button.Add(actionHost);
				Button.Add(_marker);
				Portrait = new ActorPortrait(image, silhouette, index + 1, true);
			}

			public string ActorId { get; }

			public Button Button { get; }

			public NeedRing Ring { get; }

			public VisualElement Action { get; }

			public ActorPortrait Portrait { get; }

			public Transform View { get; set; }

			public void ShowLevel(NeedLevel level)
			{
				if (_shownLevel == level)
				{
					return;
				}

				_shownLevel = level;
				Button.EnableInClassList(WarningClass, level == NeedLevel.Warning);
				Button.EnableInClassList(CriticalClass, level == NeedLevel.Critical);
				_marker.text = level == NeedLevel.Critical ? CriticalMarker : level == NeedLevel.Warning ? WarningMarker : string.Empty;
			}

			private static VisualElement CreatePart(string className)
			{
				VisualElement part = new VisualElement { pickingMode = PickingMode.Ignore };
				part.AddToClassList(className);

				return part;
			}
		}
	}
}
