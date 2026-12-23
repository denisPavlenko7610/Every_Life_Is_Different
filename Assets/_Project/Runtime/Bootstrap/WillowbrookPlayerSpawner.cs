using System;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Bootstrap
{
	public sealed class WillowbrookPlayerSpawner : IStartable, IDisposable
	{
		private readonly CharacterViewFactory _factory;
		private readonly GameSession _session;
		private readonly TownVisits _visits;
		private readonly PrototypeCameraController _cameraRig;
		private readonly GameObject _prefab;
		private readonly InteractionHudView _hud;
		private readonly TownInteractionController _interaction;
		private CharacterView _view;

		public WillowbrookPlayerSpawner(CharacterViewFactory factory, GameSession session, TownVisits visits,
			PrototypeCameraController cameraRig, InteractionHudView hud, TownInteractionController interaction, [InjectKey("playerPrefab")] GameObject prefab)
		{
			_factory = factory;
			_session = session;
			_visits = visits;
			_cameraRig = cameraRig;
			_prefab = prefab;
			_hud = hud;
			_interaction = interaction;
		}

		public CharacterView View => _view;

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

			Vector3 position = new Vector3(home.Arrival.X, home.Arrival.Y, home.Arrival.Z);
			_view = _factory.Create(_session.Characters.Get(_session.PlayerActorId), _prefab, position, Quaternion.identity);
			_cameraRig.BindHomeTarget(_view.transform);
			_cameraRig.ResetToHome(true);
			_hud.BindCamera(_cameraRig.ViewCamera);
			_hud.BindActor(_session.PlayerActorId, _view.transform);
			_interaction.BindActor(_view);
		}

		public void Dispose()
		{
			if (_view != null)
			{
				if (_hud != null)
				{
					_hud.UnbindActor(_view.transform);
				}

				_view.UnbindSimulation();
				UnityEngine.Object.Destroy(_view.gameObject);
			}

			_view = null;
		}
	}
}
