using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Cameras;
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
		private const string ButtonClass = "button";
		private const string ControlKey = "hud.control_character";
		private const string MemberKey = "hud.household_member";
		private const string NameArgument = "name";
		private const string NumberArgument = "number";
		private const int MinimumMembers = 2;

		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly GameSession _session;
		private readonly List<Character> _members = new List<Character>();
		private readonly List<Button> _buttons = new List<Button>();
		private VisualElement _container;
		private PrototypeCameraController _camera;
		private int _shownCount = -1;

		public HouseholdSwitcherView(UIDocument document, TextService text, GameSession session)
		{
			_document = document ?? throw new ArgumentNullException(nameof(document));
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		public void Start()
		{
			_container = _document.rootVisualElement.Q(ContainerName);

			if (_container == null)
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
			if (_container != null && _session.Characters.All.Count != _shownCount)
			{
				Rebuild();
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
			_container.Clear();
			_buttons.Clear();
			_members.Clear();
			_container = null;
		}

		private void Rebuild()
		{
			_shownCount = _session.Characters.All.Count;
			_container.Clear();
			_buttons.Clear();
			_members.Clear();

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
				Button button = new Button(() => Select(actorId)) { name = "household-" + actorId };
				button.AddToClassList(ButtonClass);
				button.AddToClassList(MemberClass);
				_container.Add(button);
				_buttons.Add(button);
			}

			_container.EnableInClassList(HiddenClass, _members.Count < MinimumMembers);
			RefreshTexts();
			RefreshSelection();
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

		private void OnControlledActorChanged(string actorId)
		{
			RefreshSelection();
		}

		private void OnLanguageChanged(string language)
		{
			RefreshTexts();
		}

		private void RefreshTexts()
		{
			for (int index = 0; index < _members.Count; index++)
			{
				string name = DisplayName(_members[index], index + 1);
				Button button = _buttons[index];
				button.text = Initial(_members[index], index + 1);
				button.tooltip = _text.Format(ControlKey, new TextArguments().Text(NameArgument, name));
			}
		}

		private void RefreshSelection()
		{
			for (int index = 0; index < _members.Count; index++)
			{
				_buttons[index].EnableInClassList(SelectedClass, _members[index].Id == _session.ControlledActorId);
			}
		}

		private string DisplayName(Character character, int number)
		{
			return IsNamed(character)
				? character.Name
				: _text.Format(MemberKey, new TextArguments().Integer(NumberArgument, number));
		}

		private static string Initial(Character character, int number)
		{
			return IsNamed(character)
				? char.ToUpperInvariant(character.Name[0]).ToString()
				: number.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}

		private static bool IsNamed(Character character)
		{
			return !string.IsNullOrWhiteSpace(character.Name) && character.Name != character.Id;
		}
	}
}
