using LifeSim.Infrastructure.Localization;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using NUnit.Framework;
using RD.Foundation;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class SettingsStorageTests
	{
		private const string LanguageRow = "interface.language";
		private bool _hadLanguage;
		private string _language;

		[SetUp]
		public void Remember()
		{
			_hadLanguage = PlayerPrefs.HasKey(LanguagePreference.StorageKey);
			_language = PlayerPrefs.GetString(LanguagePreference.StorageKey, string.Empty);
		}

		[TearDown]
		public void Restore()
		{
			if (_hadLanguage)
			{
				PlayerPrefs.SetString(LanguagePreference.StorageKey, _language);
			}
			else
			{
				PlayerPrefs.DeleteKey(LanguagePreference.StorageKey);
			}
		}

		[Test]
		public void LanguageRowUsesTheExistingLanguagePreference()
		{
			MemoryKeyValueStore inner = new MemoryKeyValueStore();
			SettingsKeyValueStore store = new SettingsKeyValueStore(inner, new LanguagePreference(), LanguageRow);

			store.Write(LanguageRow, "ja");

			Assert.AreEqual("ja", PlayerPrefs.GetString(LanguagePreference.StorageKey));
			Assert.IsFalse(inner.TryRead(LanguageRow, out string _));
			Assert.IsTrue(store.TryRead(LanguageRow, out string stored));
			Assert.AreEqual("ja", stored);
		}

		[Test]
		public void OtherRowsGoToTheSettingsStoreAndResetDoesNotEraseTheLanguage()
		{
			MemoryKeyValueStore inner = new MemoryKeyValueStore();
			SettingsKeyValueStore store = new SettingsKeyValueStore(inner, new LanguagePreference(), LanguageRow);
			store.Write(LanguageRow, "de");
			store.Write("interface.ui-scale", "150");

			Assert.IsTrue(inner.TryRead("interface.ui-scale", out string scale));
			Assert.AreEqual("150", scale);

			store.Delete(LanguageRow);
			store.Delete("interface.ui-scale");

			Assert.AreEqual("de", PlayerPrefs.GetString(LanguagePreference.StorageKey));
			Assert.IsFalse(store.TryRead("interface.ui-scale", out string _));
		}

		[Test]
		public void UnsupportedStoredLanguageIsIgnored()
		{
			PlayerPrefs.SetString(LanguagePreference.StorageKey, "xx");
			SettingsKeyValueStore store = new SettingsKeyValueStore(new MemoryKeyValueStore(), new LanguagePreference(), LanguageRow);

			Assert.IsFalse(store.TryRead(LanguageRow, out string _));
		}

		[Test]
		public void UiScaleShrinksTheReferenceResolution()
		{
			Assert.AreEqual(new Vector2Int(1280, 720), UiPreferences.ScaledReference(new Vector2Int(1920, 1080), 1.5f));
			Assert.AreEqual(new Vector2Int(1536, 864), UiPreferences.ScaledReference(new Vector2Int(1920, 1080), 1.25f));
			Assert.AreEqual(new Vector2Int(1920, 1080), UiPreferences.ScaledReference(new Vector2Int(1920, 1080), 1f));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => UiPreferences.ScaledReference(new Vector2Int(1920, 1080), 0f));
		}
	}
}
