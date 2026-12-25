using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.World
{
	public sealed class TownVisits
	{
		public const string ActionId = "visit_entrance";
		public const string EntranceDefinitionId = "town_entrance";
		public const int VisitMinutes = 1;

		private readonly GameSession _session;
		private readonly List<TownEntrance> _entrances;
		private readonly string _homeDwellingId;

		public TownVisits(GameSession session, CityDefinition city, IEnumerable<TownEntrance> entrances, string homeDwellingId)
		{
			_session = session;
			City = city;
			_entrances = new List<TownEntrance>(entrances);
			_homeDwellingId = homeDwellingId;

			foreach (TownEntrance entrance in _entrances)
			{
				bool accessible = entrance.IsPublic || entrance.DwellingId != null && entrance.DwellingId == _homeDwellingId;

				if (_session.Objects.Contains(entrance.Id))
				{
					continue;
				}

				_session.Objects.Register(entrance.Id, EntranceDefinitionId, new[] { entrance.SlotId },
					accessible ? WorldObjectAccess.Accessible : WorldObjectAccess.Inaccessible, entrance.Arrival);
			}
		}

		public CityDefinition City { get; }

		public static ActionDefinition VisitAction()
		{
			return new ActionDefinition(ActionId, VisitMinutes, "none", "", "", "", EntranceDefinitionId, "",
				EditionAvailability.AllEditions, ContentStatus.Implemented);
		}

		public static ItemDefinition EntranceItem()
		{
			return new ItemDefinition(EntranceDefinitionId, "world", 0, 1, 0, 0m, 0m, "world",
				new[] { ActionId }, EditionAvailability.AllEditions);
		}

		public bool IsHome(LotDefinition lot)
		{
			foreach (DwellingDefinition dwelling in lot.Dwellings)
			{
				if (dwelling.Id == _homeDwellingId)
				{
					return true;
				}
			}

			return false;
		}

		public IReadOnlyList<Character> KnownResidentsOf(LotDefinition lot)
		{
			List<Character> residents = new List<Character>();

			if (!_session.IsDisposed && lot != null && IsHome(lot))
			{
				foreach (Character character in _session.Characters.All)
				{
					if (character.Control == CharacterControl.Player)
					{
						residents.Add(character);
					}
				}
			}

			return residents;
		}

		public TownEntrance DestinationFor(LotDefinition lot)
		{
			if (_session.IsDisposed || lot == null)
			{
				return null;
			}

			Character actor = _session.Characters.Get(_session.ControlledActorId);
			TownEntrance closest = null;
			float best = float.PositiveInfinity;

			foreach (TownEntrance entrance in _entrances)
			{
				if (entrance.LotId != lot.Id || !_session.Objects.TryGet(entrance.Id, out WorldObject target)
					|| !target.IsAccessible || !CanEnter(actor, entrance))
				{
					continue;
				}

				float distance = actor.State.HasPosition ? actor.State.Position.DistanceTo(entrance.Arrival) : 0f;

				if (distance < best)
				{
					closest = entrance;
					best = distance;
				}
			}

			return closest;
		}

		public EnqueueResult Visit(string placeOrDwellingId, string entranceId)
		{
			if (_session.IsDisposed)
			{
				return new EnqueueResult(0, ActionFailure.Unavailable);
			}

			Character actor = _session.Characters.Get(_session.ControlledActorId);

			foreach (TownEntrance entrance in _entrances)
			{
				if (entrance.Id == entranceId && entrance.DestinationId == placeOrDwellingId)
				{
					return CanEnter(actor, entrance)
						? _session.Queue.Enqueue(new ActionCommand(actor.Id, entrance.Id, entrance.SlotId, ActionId))
						: new EnqueueResult(0, ActionFailure.Unavailable);
				}
			}

			return new EnqueueResult(0, ActionFailure.UnknownTarget);
		}

		public string TargetLabelKey(string entranceId)
		{
			foreach (TownEntrance entrance in _entrances)
			{
				if (entrance.Id != entranceId)
				{
					continue;
				}

				foreach (LotDefinition lot in City.Lots)
				{
					if (lot.Id == entrance.LotId)
					{
						return IsHome(lot) ? "home.current" : lot.LabelKey;
					}
				}
			}

			return null;
		}

		public void RemoveLot(string lotId)
		{
			foreach (TownEntrance entrance in _entrances)
			{
				if (entrance.LotId == lotId)
				{
					_session.Objects.Remove(entrance.Id);
				}
			}
		}

		private bool CanEnter(Character actor, TownEntrance entrance)
		{
			return entrance.IsPublic || actor.Control == CharacterControl.Player && entrance.DwellingId != null
				&& entrance.DwellingId == _homeDwellingId;
		}
	}

	public sealed class TownEntrance
	{
		public TownEntrance(string lotId, string id, string destinationId, string dwellingId, bool isPublic, WorldPosition arrival)
		{
			LotId = lotId;
			Id = WorldLayoutId.Append(lotId, id);
			SlotId = WorldLayoutId.Append(Id, "arrival");
			DestinationId = destinationId;
			DwellingId = dwellingId;
			IsPublic = isPublic;
			Arrival = arrival;
		}

		public string LotId { get; }
		public string Id { get; }
		public string SlotId { get; }
		public string DestinationId { get; }
		public string DwellingId { get; }
		public bool IsPublic { get; }
		public WorldPosition Arrival { get; }
	}
}
