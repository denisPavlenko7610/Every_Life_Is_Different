using System.Collections;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Infrastructure.Localization;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class HouseholdSwitcherPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string SecondActorId = "actor.household.b";
		private const string NamedActorId = "actor.household.c";
		private const string NamedActorName = "Mira";
		private const string NpcActorId = "actor.household.npc";
		private const decimal SecondCash = 77m;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private GameSession _session;
		private TextService _text;
		private UiRouter _router;
		private VisualElement _root;
		private VisualElement _switcher;
		private bool _hadStoredLanguage;
		private string _storedLanguage;

		[UnitySetUp]
		public IEnumerator Load()
		{
			_hadStoredLanguage = PlayerPrefs.HasKey(LanguagePreference.StorageKey);
			_storedLanguage = PlayerPrefs.GetString(LanguagePreference.StorageKey, string.Empty);
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_session = scope.Container.Resolve<GameSession>();
			_text = scope.Container.Resolve<TextService>();
			_router = scope.Container.Resolve<UiRouter>();
			_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			_switcher = _root.Q(HouseholdSwitcherView.ContainerName);
		}

		[TearDown]
		public void RestoreLanguage()
		{
			if (_hadStoredLanguage)
			{
				PlayerPrefs.SetString(LanguagePreference.StorageKey, _storedLanguage);
			}
			else
			{
				PlayerPrefs.DeleteKey(LanguagePreference.StorageKey);
			}

			PlayerPrefs.Save();
		}

		[UnityTest]
		public IEnumerator SinglePlayerHidesTheSwitcherAndNpcsNeverAppear()
		{
			Assert.IsNotNull(_switcher);
			Assert.IsTrue(_switcher.ClassListContains("hidden"));

			Register(NpcActorId, CharacterControl.Npc);
			yield return Settle();

			Assert.IsTrue(_switcher.ClassListContains("hidden"));
			Assert.IsNull(_switcher.Q<Button>("household-" + NpcActorId));
		}

		[UnityTest]
		public IEnumerator ChoosingAMemberControlsItAndRedrawsTheHud()
		{
			Register(SecondActorId, CharacterControl.Player);
			Register(NpcActorId, CharacterControl.Npc);
			yield return Settle();

			Assert.IsFalse(_switcher.ClassListContains("hidden"));
			Assert.AreEqual(2, _switcher.Query<Button>(className: HouseholdSwitcherView.MemberClass).ToList().Count);
			Button first = _switcher.Q<Button>("household-" + _session.PlayerActorId);
			Button second = _switcher.Q<Button>("household-" + SecondActorId);
			Assert.IsTrue(first.ClassListContains(HouseholdSwitcherView.SelectedClass));
			Assert.IsFalse(second.ClassListContains(HouseholdSwitcherView.SelectedClass));
			Assert.Greater(second.worldBound.width, 0f);

			Click(second);
			yield return Settle();

			Assert.AreEqual(SecondActorId, _session.ControlledActorId);
			Assert.IsFalse(first.ClassListContains(HouseholdSwitcherView.SelectedClass));
			Assert.IsTrue(second.ClassListContains(HouseholdSwitcherView.SelectedClass));
			Assert.AreEqual(_text.FormatValue("amount", new TextArguments().Money("amount", Money.FromUnits(SecondCash))), _root.Q<Label>("money-label").text);

			Click(first);
			yield return Settle();

			Assert.AreEqual(_session.PlayerActorId, _session.ControlledActorId);
			Assert.IsTrue(first.ClassListContains(HouseholdSwitcherView.SelectedClass));
		}

		[UnityTest]
		public IEnumerator PauseScrimBlocksTheSwitcherUntilThePauseCloses()
		{
			Register(SecondActorId, CharacterControl.Player);
			yield return Settle();

			Assert.IsTrue(_router.Back());
			yield return Settle();
			Button second = _switcher.Q<Button>("household-" + SecondActorId);
			VisualElement picked = _root.panel.Pick(second.worldBound.center);
			Assert.IsFalse(second == picked || second.Contains(picked));

			Assert.IsTrue(_router.Back());
			yield return Settle();
			picked = _root.panel.Pick(second.worldBound.center);
			Assert.IsTrue(second == picked || second.Contains(picked));
		}

		[UnityTest]
		public IEnumerator NamesAndTooltipsComeFromTheTextServiceInEveryLocale()
		{
			Register(SecondActorId, CharacterControl.Player);
			_session.Ledger.OpenAccount("account." + NamedActorId, NamedActorId, Money.Zero, _session.Clock.Tick);
			_session.Characters.Register(new CharacterDefinition(NamedActorId, NamedActorName, CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				CharacterControl.Player, "account." + NamedActorId);
			yield return Settle();

			Button second = _switcher.Q<Button>("household-" + SecondActorId);
			Button named = _switcher.Q<Button>("household-" + NamedActorId);
			Assert.AreEqual("M", named.text);
			Assert.AreEqual("2", second.text);

			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);
				yield return null;

				string member = _text.Format("hud.household_member", new TextArguments().Integer("number", 2));
				string expected = _text.Format("hud.control_character", new TextArguments().Text("name", member));
				string namedTooltip = _text.Format("hud.control_character", new TextArguments().Text("name", NamedActorName));

				Assert.IsFalse(member.StartsWith("["), locale + " " + member);
				Assert.IsFalse(expected.StartsWith("["), locale + " " + expected);
				StringAssert.Contains("2", member, locale);
				StringAssert.Contains(NamedActorName, namedTooltip, locale);
				Assert.AreEqual(expected, second.tooltip, locale);
				Assert.AreEqual(namedTooltip, named.tooltip, locale);
			}
		}

		private void Register(string actorId, CharacterControl control)
		{
			string accountId = "account." + actorId;
			_session.Ledger.OpenAccount(accountId, actorId, Money.FromUnits(SecondCash), _session.Clock.Tick);
			_session.Characters.Register(actorId, control, accountId);
		}

		private static void Click(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static IEnumerator Settle()
		{
			yield return null;
			yield return null;
			yield return null;
		}
	}
}
