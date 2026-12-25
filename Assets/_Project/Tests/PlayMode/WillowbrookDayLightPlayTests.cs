using System.Collections;
using System.IO;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Lighting;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookDayLightPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string HomeLightName = "Home Light";
		private const string PauseOwner = "test.daylight";
		private const int SettleFrames = 5;
		private const float NeighbourDistance = 30f;

		private GameSession _session;
		private DayLightView _view;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_session = Object.FindAnyObjectByType<WillowbrookScope>().Session;
			_view = Object.FindAnyObjectByType<DayLightView>();
		}

		[UnityTest]
		public IEnumerator LightFollowsTheGameClockThroughTheDay()
		{
			Light sun = RenderSettings.sun;
			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			rig.SmoothMotion = false;
			Vector3 actor = Object.FindAnyObjectByType<CharacterView>().transform.position;
			rig.FocusCharacter(actor);

			yield return At(8, "morning");
			float morning = sun.intensity;
			Light home = _view.GetComponentsInChildren<Light>(true).Single(lamp => lamp.name == HomeLightName);
			float homeByDay = home.intensity;
			Assert.IsTrue(home.enabled);
			Assert.Greater(homeByDay, 0f);
			Assert.AreEqual(0f, _view.LampStrength);
			Assert.AreEqual(0, LitLamps());

			yield return At(13, "day");
			Assert.Greater(sun.intensity, morning * 0.9f);
			Assert.AreEqual(0, LitLamps());

			yield return At(19, "evening");
			Assert.Greater(LitLamps(), 0);

			yield return At(23, "night");
			Assert.AreEqual(1f, _view.LampStrength);
			Assert.Greater(home.intensity, homeByDay);
			Assert.Less(sun.intensity, morning * 0.3f);
			Assert.Greater(LitLamps(), 0);
			Light door = _view.GetComponentsInChildren<Light>(true).First(lamp => lamp.name == "Door Lamp" && Vector3.Distance(lamp.transform.position, actor) > NeighbourDistance);
			rig.FocusCharacter(door.transform.position + Vector3.down * door.transform.position.y);

			yield return At(23, "night-door");
			Assert.IsFalse(Object.FindObjectsByType<Renderer>().SelectMany(part => part.sharedMaterials).Any(material => material == _view.LampSource));
		}

		private IEnumerator At(int hour, string name)
		{
			GameClockSnapshot snapshot = _session.Clock.CaptureSnapshot();
			snapshot.Tick += hour * GameCalendar.MinutesPerHour - _session.Clock.Now.MinuteOfDay;
			_session.Clock.RestoreSnapshot(snapshot, PauseOwner);

			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;
			}

			ScreenCapture.CaptureScreenshot(Path.GetFullPath("Builds/VIS-03-" + name + ".png"));
			yield return null;
			yield return null;
		}

		private int LitLamps()
		{
			int lit = 0;

			foreach (Light lamp in _view.GetComponentsInChildren<Light>(true))
			{
				lit += lamp.enabled && lamp.name != HomeLightName ? 1 : 0;
			}

			return lit;
		}
	}
}
