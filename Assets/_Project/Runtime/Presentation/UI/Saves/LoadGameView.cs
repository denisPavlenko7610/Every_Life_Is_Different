using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Saves
{
	public sealed class LoadGameView : IDisposable
	{
		private const string TitleKey = "menu.load";
		private const string BackKey = "common.back";
		private const string EmptyKey = "error.load";

		private readonly VisualElement _root;
		private readonly TextService _text;
		private readonly ISavedGames _saves;
		private readonly Label _title;
		private readonly ScrollView _list;
		private readonly Button _back;
		private IReadOnlyList<SavedLife> _lives = Array.Empty<SavedLife>();

		public LoadGameView(VisualElement root, TextService text, ISavedGames saves)
		{
			_root = root ?? throw new ArgumentNullException(nameof(root));
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_saves = saves ?? throw new ArgumentNullException(nameof(saves));
			_title = root.Q<Label>("load-title");
			_list = root.Q<ScrollView>("load-list");
			_back = root.Q<Button>("load-back");
			_back.clicked += Close;
			_root.RegisterCallback<NavigationCancelEvent>(OnCancel);
			_text.LanguageChanged += OnLanguageChanged;
			_root.style.display = DisplayStyle.None;
		}

		public event Action Closed;

		public event Action<string> LifeChosen;

		public void Open()
		{
			_lives = _saves.Lives();
			_root.style.display = DisplayStyle.Flex;
			Fill();
			_root.schedule.Execute(() => (_list.Q<Button>() ?? _back).Focus());
		}

		public void Dispose()
		{
			_back.clicked -= Close;
			_root.UnregisterCallback<NavigationCancelEvent>(OnCancel);
			_text.LanguageChanged -= OnLanguageChanged;
			Closed = null;
			LifeChosen = null;
		}

		private void Close()
		{
			_root.style.display = DisplayStyle.None;
			Closed?.Invoke();
		}

		private void Choose(string lifeId)
		{
			Close();
			LifeChosen?.Invoke(lifeId);
		}

		private void Fill()
		{
			_title.text = _text.Get(TitleKey);
			_back.text = _text.Get(BackKey);
			_list.Clear();

			foreach (SavedLife life in _lives)
			{
				_list.Add(CreateRow(life));
			}

			if (_lives.Count == 0)
			{
				Label empty = new Label(_text.Get(EmptyKey));
				empty.AddToClassList("ui-state");
				_list.Add(empty);
			}
		}

		private Button CreateRow(SavedLife life)
		{
			Button row = new Button(() => Choose(life.LifeId));
			row.AddToClassList("button");
			row.AddToClassList("load-life");
			VisualElement icon = CreatePart("load-life__icon");
			VisualElement glyph = CreatePart("menu-glyph");
			glyph.AddToClassList("menu-glyph--sandbox");
			icon.Add(glyph);
			row.Add(icon);
			VisualElement texts = CreatePart("load-life__text");
			texts.Add(CreateLabel(SavedLifeText.GameTimeOf(_text, life), "load-life__title"));
			texts.Add(CreateLabel(SavedLifeText.SavedAtOf(_text, life), "load-life__saved"));
			row.Add(texts);

			return row;
		}

		private static VisualElement CreatePart(string className)
		{
			VisualElement part = new VisualElement { pickingMode = PickingMode.Ignore };
			part.AddToClassList(className);

			return part;
		}

		private static Label CreateLabel(string text, string className)
		{
			Label label = new Label(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);

			return label;
		}

		private void OnCancel(NavigationCancelEvent evt)
		{
			evt.StopPropagation();
			Close();
		}

		private void OnLanguageChanged(string language)
		{
			Fill();
		}
	}
}
