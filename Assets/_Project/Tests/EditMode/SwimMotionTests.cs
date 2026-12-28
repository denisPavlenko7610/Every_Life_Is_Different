using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class SwimMotionTests
	{
		private readonly List<GameObject> _gameObjects = new List<GameObject>();
		private readonly List<Object> _assets = new List<Object>();

		[TearDown]
		public void TearDown()
		{
			foreach (GameObject gameObject in _gameObjects)
			{
				Object.DestroyImmediate(gameObject);
			}

			foreach (Object asset in _assets)
			{
				Object.DestroyImmediate(asset);
			}

			_gameObjects.Clear();
			_assets.Clear();
		}

		[Test]
		public void ResumedSwimmer_StartsInWaterAndLeavesAtTheDeck()
		{
			HomePlan plan = new HomePlan(5, 5);

			for (int z = 0; z < plan.Depth; z++)
			{
				for (int x = 0; x < plan.Width; x++)
				{
					plan.SetGround(x, z, HomeGround.Pool);
				}
			}

			HomePool pool = HomePool.Of(plan).Single();
			GameObject buildingObject = new GameObject("building");
			_gameObjects.Add(buildingObject);
			HomeBuilding building = buildingObject.AddComponent<HomeBuilding>();
			GameObject root = new GameObject("pool root");
			_gameObjects.Add(root);
			ActionDefinitionAsset swim = ScriptableObject.CreateInstance<ActionDefinitionAsset>();
			_assets.Add(swim);
			PoolLane lane = PoolLane.Create(root.transform, building, pool, "home.", swim);
			SwimMotion motion = new SwimMotion(lane, true);

			Assert.That(motion.IsInWater, Is.True);
			Assert.That(motion.ClipKey, Is.EqualTo(SwimMotion.TreadKey));

			motion.Leave();

			for (int index = 0; index < 100 && !motion.IsDone; index++)
			{
				motion.Advance(10f);
			}

			Assert.That(motion.IsDone, Is.True);
			Assert.That(Vector3.Distance(motion.Position, lane.Deck), Is.LessThan(0.02f));
		}
 	}
}