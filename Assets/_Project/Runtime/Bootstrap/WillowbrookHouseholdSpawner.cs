using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Bootstrap
{
	public sealed class WillowbrookHouseholdSpawner : IStartable, ITickable, IDisposable
	{
		private const float MemberSpacing = 0.8f;
		private const float PlacementRadius = 1.5f;

		private readonly CharacterViewFactory _factory;
		private readonly GameSession _session;
		private readonly TownVisits _visits;
		private readonly PrototypeCameraController _cameraRig;
		private readonly GameObject _prefab;
		private readonly CharacterCatalog _catalog;
		private readonly Transform _locations;
		private readonly InteractionHudView _hud;
		private readonly TownInteractionController _interaction;
		private readonly Dictionary<string, CharacterView> _views = new Dictionary<string, CharacterView>(StringComparer.Ordinal);
		private Vector3 _arrival;
		private CharacterView _controlled;
		private int _seenCharacters;

		public WillowbrookHouseholdSpawner(CharacterViewFactory factory, GameSession session, TownVisits visits,
			PrototypeCameraController cameraRig, InteractionHudView hud, TownInteractionController interaction, [InjectKey("playerPrefab")] GameObject prefab,
			CharacterCatalog catalog,
			[InjectKey("townLocations")] Transform locations
		)
		{
			_factory = factory;
			_session = session;
			_visits = visits;
			_cameraRig = cameraRig;
			_prefab = prefab;
			_catalog = catalog;
			_locations = locations;
			_hud = hud;
			_interaction = interaction;
		}

		public void Start()
		{
			TownEntrance home = null;

			foreach (LotDefinition lot in _visits.City.Lots)
			{
				if (_visits.IsHome(lot))
				{
					home = _visits.DestinationFor(lot);
				}
			}

			if (home == null)
			{
				throw new InvalidOperationException("The player's home dwelling has no accessible entrance in " + _visits.City.Id + ".");
			}

			_arrival = new Vector3(home.Arrival.X, home.Arrival.Y, home.Arrival.Z);
			SpawnHousehold();
			_session.ControlledActorChanged += OnControlledActorChanged;
			Bind(_session.ControlledActorId);
			_cameraRig.ResetToHome(true);
			_hud.BindCamera(_cameraRig.ViewCamera);
		}

		public void Tick()
		{
			if (!_session.IsDisposed && _session.Characters.All.Count != _seenCharacters)
			{
				SpawnHousehold();
			}
		}

		public void Dispose()
		{
			_session.ControlledActorChanged -= OnControlledActorChanged;

			foreach (CharacterView view in _views.Values)
			{
				if (view == null)
				{
					continue;
				}

				if (_hud != null)
				{
					_hud.UnbindActor(view.transform);
				}

				view.UnbindSimulation();
				UnityEngine.Object.Destroy(view.gameObject);
			}

			_views.Clear();
			_controlled = null;
		}

		private void SpawnHousehold()
		{
			_seenCharacters = _session.Characters.All.Count;
			int playerIndex = 0;
			int neighbourIndex = 0;

			foreach (Character character in _session.Characters.All)
			{
				if (character.Control == CharacterControl.Player)
				{
					if (!_views.ContainsKey(character.Id))
				{
						Vector3 position = SpawnPosition(_arrival, playerIndex);
						_views.Add(character.Id, _factory.Create(character, _prefab, position, Quaternion.identity));
			}

					playerIndex++;
					continue;
				}

				if (!_views.ContainsKey(character.Id))
				{
					Transform entrance = _locations.Find(WillowbrookScope.ArrivalPath(character.State.HomeId));
					Vector3 position = SpawnPosition(entrance.position, neighbourIndex);
					_views.Add(
						character.Id,
						_factory.Create(character, _catalog, character.AppearanceId, position, entrance.rotation)
					);
				}

				neighbourIndex++;
			}
		}

		private static Vector3 SpawnPosition(Vector3 arrival, int index)
		{
			Vector3 offset = arrival + Vector3.right * (MemberSpacing * index);

			return NavMesh.SamplePosition(offset, out NavMeshHit hit, PlacementRadius, NavMesh.AllAreas) && index > 0 ? hit.position : arrival;
		}

		private void OnControlledActorChanged(string actorId)
		{
			SpawnHousehold();
			_controlled?.StopStroll();
			Bind(actorId);
		}

		private void Bind(string actorId)
		{
			_controlled = _views[actorId];
			_cameraRig.BindHomeTarget(_controlled.transform);
			_hud.BindActor(actorId, _controlled.transform);
			_interaction.BindActor(_controlled);
		}
	}
}
