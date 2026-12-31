using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class ActionChecks
	{
		private const float ConversationDistance = 1.1f;

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly GameEdition _edition;
		private readonly Func<ActionCommand, decimal?> _foodValueOf;
		private readonly FoodActionHandler _foodActionHandler;
		private readonly HouseholdActionHandler _householdActionHandler;
		private readonly Ledger _ledger;
		private readonly ITravelRouteProvider _travelRouteProvider;
		private readonly SocialActionHandler _socialActionHandler;
		private readonly ActiveActionSet _active;

		internal ActionChecks(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			GameEdition edition,
			Func<ActionCommand, decimal?> foodValueOf,
			FoodActionHandler foodActionHandler,
			Ledger ledger,
			ITravelRouteProvider travelRouteProvider,
			SocialActionHandler socialActionHandler,
			ActiveActionSet active)
		{
			_catalog = catalog;
			_characters = characters;
			_objects = objects;
			_edition = edition;
			_foodValueOf = foodValueOf;
			_foodActionHandler = foodActionHandler;
			_householdActionHandler = new HouseholdActionHandler(catalog, objects);
			_ledger = ledger;
			_travelRouteProvider = travelRouteProvider;
			_socialActionHandler = socialActionHandler;
			_active = active;
		}

		internal ActionFailure Prepare(
			ActionCommand command,
			out ActionDefinition definition,
			out IReadOnlyList<ActionEffect> effects,
			out FoodActionPlan foodPlan,
			out SocialActionPlan socialPlan,
			string executionId = null,
			FoodActionPlan activeFoodPlan = null)
		{
			definition = null;
			effects = null;
			foodPlan = null;
			socialPlan = null;

			if (!_characters.Contains(command.ActorId))
			{
				return ActionFailure.UnknownActor;
			}

			if (!_catalog.TryGetAction(command.ActionId, out definition))
			{
				return ActionFailure.UnknownAction;
			}

			if (!IsPlayable(definition))
			{
				return ActionFailure.Unavailable;
			}

			Character actor = _characters.Get(command.ActorId);

			if (executionId == null && definition.IsHeavy && !actor.Needs.AllowsHeavyActions)
			{
				return actor.Needs.IsExhausted ? ActionFailure.TooTired : ActionFailure.TooHungry;
			}

			if (definition.RequiredFundsMinorUnits > 0
				&& (_ledger == null || !_ledger.HasAccount(actor.AccountId)
					|| _ledger.BalanceOf(actor.AccountId).MinorUnits < definition.RequiredFundsMinorUnits))
			{
				return ActionFailure.Unavailable;
			}

			bool isSocialAction = SocialActionHandler.IsSocialActionId(command.ActionId);

			if (_socialActionHandler != null
				&& !_active.IsSlotFreeFor(SocialActionHandler.ConversationSlotId(command.ActorId), command.ActorId))
			{
				return ActionFailure.SlotOccupied;
			}

			if (isSocialAction)
			{
				int remainingDurationTicks = RemainingDurationTicks(executionId, definition.Minutes);

				if (_socialActionHandler == null
					|| !_socialActionHandler.TryPrepare(command, definition, out effects, out socialPlan, remainingDurationTicks))
				{
					return ActionFailure.Unavailable;
				}

				if (SocialActionHandler.IsConversationActionId(command.ActionId))
				{
					foreach (ActionReservation reservation in command.Reservations)
					{
						if (!_characters.Contains(reservation.TargetId))
						{
							return ActionFailure.UnknownTarget;
						}

						if (reservation.TargetId != command.ActorId && _active.CurrentOf(reservation.TargetId) != null)
						{
							return ActionFailure.SlotOccupied;
						}

						if (!_active.IsSlotFreeFor(reservation.SlotId, command.ActorId))
						{
							return ActionFailure.SlotOccupied;
						}
					}

					return ActionFailure.None;
				}
			}

			for (int index = 0; index < command.Reservations.Count; index++)
			{
				ActionReservation reservation = command.Reservations[index];

				if (!_objects.TryGet(reservation.TargetId, out WorldObject target))
				{
					return ActionFailure.UnknownTarget;
				}

				if (!target.IsAccessible || target.IsForeignTo(actor.State.HomeId))
				{
					return ActionFailure.Unavailable;
				}

				if (!target.HasSlot(reservation.SlotId))
				{
					return ActionFailure.UnknownSlot;
				}

				if (!_active.IsSlotFreeFor(reservation.SlotId, command.ActorId))
				{
					return ActionFailure.SlotOccupied;
				}
			}

			if (isSocialAction)
			{
				return ActionFailure.None;
			}

			if (_householdActionHandler.Handles(command.ActionId))
			{
				if (!_householdActionHandler.TryCreateEffects(command, definition, out effects))
				{
					return ActionFailure.Unavailable;
				}

				effects = _householdActionHandler.WithFurnitureBonus(command, effects);

				return ActionFailure.None;
			}

			if (_foodActionHandler != null && FoodActionHandler.IsFoodActionId(command.ActionId))
			{
				if (activeFoodPlan == null)
				{
					if (!_foodActionHandler.TryCreatePlan(command, out foodPlan))
					{
						return ActionFailure.Unavailable;
					}
				}
				else
				{
					ActionExecution current = _active.CurrentOf(command.ActorId);

					if (executionId == null || current == null || current.ExecutionId != executionId
						|| !_foodActionHandler.ValidateActive(activeFoodPlan, command, executionId, current.PerformedTicks))
					{
						return ActionFailure.Unavailable;
					}

					foodPlan = activeFoodPlan;
				}

				effects = _foodActionHandler.EffectsFor(foodPlan);

				return ActionFailure.None;
			}

			if (!ActionEffectParser.TryParse(definition.EffectHint, _foodValueOf?.Invoke(command), out effects))
			{
				return ActionFailure.Unavailable;
			}

			effects = _householdActionHandler.WithFurnitureBonus(command, effects);

			return ActionFailure.None;
		}

		private int RemainingDurationTicks(string executionId, int defaultDurationTicks)
		{
			if (executionId == null || !_active.TryGetByExecution(executionId, out ActiveAction active))
			{
				return defaultDurationTicks;
			}

			return Math.Max(1, active.Execution.DurationTicks - active.Execution.PerformedTicks);
		}

		internal bool TryCreateTravelRoute(ActionCommand command, out TravelRoute travelRoute)
		{
			travelRoute = null;

			if (_travelRouteProvider == null)
			{
				return true;
			}

			if (!_characters.TryGet(command.ActorId, out Character actor) || !actor.State.HasPosition)
			{
				return false;
			}

			WorldPosition targetPosition;
			bool isConversation = SocialActionHandler.IsConversationActionId(command.ActionId);

			if (isConversation)
			{
				if (_socialActionHandler == null || !_socialActionHandler.TryGetConversationTargetPosition(command, out targetPosition))
				{
					return false;
				}
			}
			else if (!_objects.TryGet(command.TargetId, out WorldObject target) || !target.HasApproachPosition)
			{
				return false;
			}
			else
			{
				targetPosition = target.ApproachPosition;
			}

			if (!_travelRouteProvider.TryCreateRoute(command.ActorId, actor.State.Position, targetPosition, out travelRoute)
				|| travelRoute == null || travelRoute.DurationTicks == int.MaxValue)
			{
				return false;
			}

			if (isConversation)
			{
				travelRoute = travelRoute.StopShort(ConversationDistance);
			}

			return true;
		}

		internal bool HouseholdActionTargetIsValid(ActionCommand command, ActionDefinition definition)
		{
			return !_householdActionHandler.Handles(command.ActionId)
				|| _householdActionHandler.TryCreateEffects(command, definition, out IReadOnlyList<ActionEffect> _);
		}

		internal bool IsPlayable(ActionDefinition definition)
		{
			if (!definition.IsPlayableIn(_edition))
			{
				return false;
			}

			if (_foodActionHandler != null && FoodActionHandler.IsFoodActionId(definition.Id))
			{
				return true;
			}

			if (definition.Id == ActionCommand.ToggleLightActionId)
			{
				return definition.Minutes > 0;
			}

			if (SocialActionHandler.IsSocialActionId(definition.Id))
			{
				return _socialActionHandler != null && definition.Minutes > 0
					&& SocialActionHandler.SupportsDefinition(definition.Id, definition.EffectHint);
			}

			if (definition.Id == FoodActionHandler.StoreFoodActionId || definition.Id == FoodActionHandler.WashDishesActionId)
			{
				return false;
			}

			return definition.Minutes > 0 && ActionEffectParser.IsSupported(definition.EffectHint);
		}

		internal bool HasRegisteredReservations(ActionCommand command)
		{
			if (SocialActionHandler.IsSocialActionId(command.ActionId))
			{
				if (command.SocialRequest == null)
				{
					return false;
				}

				if (SocialActionHandler.IsConversationActionId(command.ActionId))
				{
					if (_socialActionHandler == null
						|| command.Reservations.Count != command.SocialRequest.TargetActorIds.Count + 1)
					{
						return false;
					}

					foreach (string targetActorId in command.SocialRequest.TargetActorIds)
					{
						if (!_characters.Contains(targetActorId)
							|| !HasRegisteredCharacterReservation(command, targetActorId))
						{
							return false;
						}
					}

					return HasRegisteredCharacterReservation(command, command.ActorId);
				}
			}

			foreach (ActionReservation reservation in command.Reservations)
			{
				if (!_objects.TryGet(reservation.TargetId, out WorldObject target) || !target.HasSlot(reservation.SlotId))
				{
					return false;
				}
			}

			return true;
		}

		private bool HasRegisteredCharacterReservation(ActionCommand command, string actorId)
		{
			string slotId = SocialActionHandler.ConversationSlotId(actorId);

			foreach (ActionReservation reservation in command.Reservations)
			{
				if (reservation.TargetId == actorId && reservation.SlotId == slotId)
				{
					return true;
				}
			}

			return false;
		}
	}
}
