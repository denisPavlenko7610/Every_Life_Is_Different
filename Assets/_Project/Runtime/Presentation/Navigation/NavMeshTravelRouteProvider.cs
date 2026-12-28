using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation;

namespace LifeSim.Presentation.Navigation
{
	public sealed class NavMeshTravelRouteProvider : ITravelRouteProvider
	{
		private readonly Dictionary<string, CharacterMover> _movers = new Dictionary<string, CharacterMover>(StringComparer.Ordinal);
		private readonly PersonTraffic _traffic = new PersonTraffic();

		public void RegisterActor(string actorId, CharacterMover mover)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (mover == null)
			{
				throw new ArgumentNullException(nameof(mover));
			}

			if (_movers.TryGetValue(actorId, out CharacterMover existing) && existing != null && !ReferenceEquals(existing, mover))
			{
				throw new InvalidOperationException("Actor '" + actorId + "' already has a registered view.");
			}

			_movers[actorId] = mover;
			_traffic.Join(mover);
		}

		public void UnregisterActor(string actorId, CharacterMover mover)
		{
			if (actorId != null && _movers.TryGetValue(actorId, out CharacterMover registered)
				&& (ReferenceEquals(registered, mover) || registered == null))
			{
				_movers.Remove(actorId);
				_traffic.Leave(registered);
			}
		}

		public bool TryGetActor(string actorId, out CharacterMover mover)
		{
			mover = null;

			return actorId != null && _movers.TryGetValue(actorId, out mover) && mover != null;
		}

		public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
		{
			route = null;

			return actorId != null && _movers.TryGetValue(actorId, out CharacterMover mover)
				&& mover != null && mover.TryCreateTravelRoute(origin, destination, out route);
		}
	}
}