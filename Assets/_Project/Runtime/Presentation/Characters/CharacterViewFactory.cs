using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace LifeSim.Presentation.Characters
{
	public sealed class CharacterViewFactory
	{
		private readonly IObjectResolver _resolver;
		private readonly GameSession _session;
		private readonly NavMeshTravelRouteProvider _routeProvider;
		private readonly InteractionPointRegistry _interactionPointRegistry;

		public CharacterViewFactory(
			IObjectResolver resolver,
			GameSession session,
			NavMeshTravelRouteProvider routeProvider,
			InteractionPointRegistry interactionPointRegistry)
		{
			_resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_routeProvider = routeProvider ?? throw new ArgumentNullException(nameof(routeProvider));
			_interactionPointRegistry = interactionPointRegistry ?? throw new ArgumentNullException(nameof(interactionPointRegistry));
		}

		public CharacterView Create(Character character, GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
		{
			if (character == null)
			{
				throw new ArgumentNullException(nameof(character));
			}

			if (prefab == null)
			{
				throw new ArgumentNullException(nameof(prefab));
			}

			character.State.SetInitialPosition(new WorldPosition(position.x, position.y, position.z));
			WorldPosition logicalPosition = character.State.Position;
			Vector3 spawnPosition = new Vector3(logicalPosition.X, logicalPosition.Y, logicalPosition.Z);
			GameObject instance = _resolver.Instantiate(prefab, spawnPosition, rotation, parent);

			try
			{
				CharacterView view = instance.GetComponent<CharacterView>();

				if (view == null)
				{
					throw new InvalidOperationException("A character view prefab must have CharacterView on its root.");
				}

				view.Bind(character);

				if (!view.Mover.Resume(spawnPosition, rotation))
				{
					throw new InvalidOperationException("Character '" + character.Id + "' could not be placed on the NavMesh.");
				}

				view.BindSimulation(_session.Actions, _session.Objects, _session.Runner, _routeProvider, _interactionPointRegistry);

				return view;
			}
			catch
			{
				UnityEngine.Object.Destroy(instance);
				throw;
			}
		}

		public IReadOnlyList<CharacterView> CreateMany(
			IReadOnlyList<Character> characters,
			IReadOnlyList<GameObject> prefabs,
			IReadOnlyList<Vector3> positions,
			Transform parent = null)
		{
			if (characters == null || prefabs == null || positions == null
				|| characters.Count == 0
				|| characters.Count != prefabs.Count
				|| characters.Count != positions.Count)
			{
				throw new ArgumentException("Actors, prefabs and positions must be non-empty lists with matching counts.");
			}

			HashSet<string> actorIds = new HashSet<string>(StringComparer.Ordinal);

			for (int index = 0; index < characters.Count; index++)
			{
				if (characters[index] == null || prefabs[index] == null || !actorIds.Add(characters[index].Id))
				{
					throw new ArgumentException("Actor and prefab entries must be non-null and actor ids must be unique.");
				}
			}

			List<CharacterView> views = new List<CharacterView>(characters.Count);

			try
			{
				for (int index = 0; index < characters.Count; index++)
				{
					CharacterView view = Create(characters[index], prefabs[index], positions[index], Quaternion.identity, parent);
					views.Add(view);
				}
			}
			catch
			{
				foreach (CharacterView view in views)
				{
					if (view != null)
					{
						UnityEngine.Object.Destroy(view.gameObject);
					}
				}

				throw;
			}

			return views.AsReadOnly();
		}
	}
}