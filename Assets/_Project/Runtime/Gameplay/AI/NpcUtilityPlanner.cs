using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.AI
{
	public sealed class NpcUtilityPlanner
	{
		private const decimal CloseChoiceNeedShare = 0.1m;

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly ActionService _actions;
		private readonly Ledger _ledger;
		private readonly NpcRandomStreams _randomStreams;
		private readonly GameEdition _edition;
		private readonly NpcUtilityWeights _weights;
		private readonly int _repetitionCooldownTicks;
		private readonly Func<ActionCommand, decimal?> _foodValueOf;
		private readonly Func<ActionCommand, IReadOnlyList<ActionEffect>> _utilityEffectsOf;
		private readonly Func<ActionCommand, int?> _durationOf;
		private readonly ITravelRouteProvider _travelRouteProvider;
		private readonly FoodShopping _foodShopping;
		private readonly SortedDictionary<string, UtilityDecision> _lastDecisions = new SortedDictionary<string, UtilityDecision>(StringComparer.Ordinal);

		public NpcUtilityPlanner(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			ActionService actions,
			Ledger ledger,
			NpcRandomStreams randomStreams,
			GameEdition edition,
			NpcUtilityWeights weights,
			int repetitionCooldownTicks,
			Func<ActionCommand, decimal?> foodValueOf = null,
			Func<ActionCommand, IReadOnlyList<ActionEffect>> utilityEffectsOf = null,
			Func<ActionCommand, int?> durationOf = null,
			ITravelRouteProvider travelRouteProvider = null,
			FoodShopping foodShopping = null)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			_randomStreams = randomStreams ?? throw new ArgumentNullException(nameof(randomStreams));

			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(nameof(edition), "Unknown game edition.");
			}

			if (weights == null)
			{
				throw new ArgumentNullException(nameof(weights));
			}

			if (repetitionCooldownTicks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(repetitionCooldownTicks), "Cooldown must not be negative.");
			}

			_edition = edition;
			_weights = weights;
			_repetitionCooldownTicks = repetitionCooldownTicks;
			_foodValueOf = foodValueOf;
			_utilityEffectsOf = utilityEffectsOf;
			_durationOf = durationOf;
			_travelRouteProvider = travelRouteProvider;
			_foodShopping = foodShopping;
		}

		public UtilityDecision Choose(string actorId, long currentTick)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (currentTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentTick), "Tick must not be negative.");
			}

			if (!_characters.TryGet(actorId, out Character actor))
			{
				throw new KeyNotFoundException("Actor '" + actorId + "' is not registered.");
			}

			if (actor.Control != CharacterControl.Npc)
			{
				return CreateDecision(null, UtilityIdleReason.NotNpc, new List<PendingCandidate>(), currentTick);
			}

			List<PendingCandidate> pending = FindCandidates(actor);
			List<PendingCandidate> eligible = new List<PendingCandidate>();

			foreach (PendingCandidate candidate in pending)
			{
				if (candidate.Rejection == UtilityCandidateRejection.None)
				{
					eligible.Add(candidate);
				}
			}

			if (eligible.Count == 0)
			{
				UtilityIdleReason reason = pending.Count == 0 ? UtilityIdleReason.NoAvailableActions : UtilityIdleReason.NoEligibleActions;

				if (_objects.All.Count == 0)
				{
					reason = UtilityIdleReason.NoKnownObjects;
				}

				return Remember(actorId, CreateDecision(null, reason, pending, currentTick));
			}

			int minimumMinutes = int.MaxValue;
			int maximumMinutes = 0;

			foreach (PendingCandidate candidate in eligible)
			{
				minimumMinutes = Math.Min(minimumMinutes, candidate.TotalDurationTicks);
				maximumMinutes = Math.Max(maximumMinutes, candidate.TotalDurationTicks);
			}

			decimal totalWeight = TotalWeight();
			decimal bestScore = decimal.MinValue;

			foreach (PendingCandidate candidate in eligible)
			{
				Score(actor, candidate, currentTick, minimumMinutes, maximumMinutes, totalWeight);

				if (candidate.Score > bestScore)
				{
					bestScore = candidate.Score;
				}
			}

			if (bestScore <= 0m)
			{
				return Remember(actorId, CreateDecision(null, UtilityIdleReason.NoPositiveUtility, pending, currentTick));
			}

			decimal tieBand = CloseChoiceBand(totalWeight);
			List<PendingCandidate> closeCandidates = new List<PendingCandidate>();

			foreach (PendingCandidate candidate in eligible)
			{
				if (candidate.Score > 0m && bestScore - candidate.Score <= tieBand)
				{
					closeCandidates.Add(candidate);
				}
			}

			PendingCandidate previous = FindPreviousChoice(actor, eligible, bestScore, totalWeight);
			PendingCandidate selected = previous ?? SelectTie(actorId, closeCandidates);

			return Remember(actorId, CreateDecision(selected, UtilityIdleReason.None, pending, currentTick));
		}

		public bool TryGetLastDecision(string actorId, out UtilityDecision decision)
		{
			return _lastDecisions.TryGetValue(actorId, out decision);
		}

		public NpcUtilityPlannerSnapshot CaptureSnapshot()
		{
			UtilityDecisionSnapshot[] decisions = new UtilityDecisionSnapshot[_lastDecisions.Count];
			int decisionIndex = 0;

			foreach (KeyValuePair<string, UtilityDecision> entry in _lastDecisions)
			{
				UtilityDecision decision = entry.Value;
				UtilityCandidateSnapshot[] candidates = new UtilityCandidateSnapshot[decision.Candidates.Count];
				int selectedIndex = -1;

				for (int candidateIndex = 0; candidateIndex < decision.Candidates.Count; candidateIndex++)
				{
					UtilityCandidateEvaluation candidate = decision.Candidates[candidateIndex];
					ActionCommand command = candidate.Command;
					candidates[candidateIndex] = new UtilityCandidateSnapshot
					{
						ActorId = command.ActorId,
						TargetId = command.TargetId,
						SlotId = command.SlotId,
						ActionId = command.ActionId,
						SocialRequest = command.SocialRequest?.CaptureSnapshot(),
						PurchaseRequest = command.PurchaseRequest?.CaptureSnapshot(),
						IsEligible = candidate.IsEligible,
						Rejection = candidate.Rejection,
						NeedFit = NpcUtilitySnapshotValue.Encode(candidate.NeedFit),
						GoalProgress = NpcUtilitySnapshotValue.Encode(candidate.GoalProgress),
						SchedulePressure = NpcUtilitySnapshotValue.Encode(candidate.SchedulePressure),
						TraitBias = NpcUtilitySnapshotValue.Encode(candidate.TraitBias),
						SocialFit = NpcUtilitySnapshotValue.Encode(candidate.SocialFit),
						Emotion = NpcUtilitySnapshotValue.Encode(candidate.Emotion),
						TimeCost = NpcUtilitySnapshotValue.Encode(candidate.TimeCost),
						RepetitionPenalty = NpcUtilitySnapshotValue.Encode(candidate.RepetitionPenalty),
						Risk = NpcUtilitySnapshotValue.Encode(candidate.Risk),
						TieBreakNoise = NpcUtilitySnapshotValue.Encode(candidate.TieBreakNoise),
						Score = NpcUtilitySnapshotValue.Encode(candidate.Score)
					};

					if (ReferenceEquals(candidate, decision.Selected))
					{
						selectedIndex = candidateIndex;
					}
				}

				decisions[decisionIndex++] = new UtilityDecisionSnapshot
				{
					ActorId = entry.Key,
					IdleReason = decision.IdleReason,
					GameTick = decision.GameTick,
					SelectedCandidateIndex = selectedIndex,
					Candidates = candidates
				};
			}

			return new NpcUtilityPlannerSnapshot { Configured = true, Decisions = decisions };
		}

		public bool TryRestoreSnapshot(NpcUtilityPlannerSnapshot snapshot)
		{
			if (snapshot == null || !snapshot.Configured)
			{
				return false;
			}

			SortedDictionary<string, UtilityDecision> restored = new SortedDictionary<string, UtilityDecision>(StringComparer.Ordinal);
			UtilityDecisionSnapshot[] decisions = snapshot.Decisions ?? new UtilityDecisionSnapshot[0];

			foreach (UtilityDecisionSnapshot saved in decisions)
			{
				if (saved == null || string.IsNullOrWhiteSpace(saved.ActorId) || saved.GameTick < 0
					|| !Enum.IsDefined(typeof(UtilityIdleReason), saved.IdleReason)
					|| saved.IdleReason == UtilityIdleReason.NotNpc || saved.Candidates == null || restored.ContainsKey(saved.ActorId)
					|| !_characters.TryGet(saved.ActorId, out Character actor) || actor.Control != CharacterControl.Npc
					|| saved.SelectedCandidateIndex < -1 || saved.SelectedCandidateIndex >= saved.Candidates.Length)
				{
					return false;
				}

				List<UtilityCandidateEvaluation> candidates = new List<UtilityCandidateEvaluation>();
				HashSet<string> candidateKeys = new HashSet<string>(StringComparer.Ordinal);
				UtilityCandidateEvaluation selected = null;

				for (int index = 0; index < saved.Candidates.Length; index++)
				{
					UtilityCandidateSnapshot candidate = saved.Candidates[index];

					if (candidate == null || candidate.ActorId != saved.ActorId || string.IsNullOrWhiteSpace(candidate.TargetId)
						|| string.IsNullOrWhiteSpace(candidate.SlotId) || string.IsNullOrWhiteSpace(candidate.ActionId)
						|| !Enum.IsDefined(typeof(UtilityCandidateRejection), candidate.Rejection)
						|| candidate.IsEligible != (candidate.Rejection == UtilityCandidateRejection.None)
						|| candidate.TieBreakNoise < 0 || candidate.TieBreakNoise >= NpcUtilitySnapshotValue.UnitsPerValue
						|| !candidateKeys.Add(candidate.TargetId + "|" + candidate.SlotId + "|" + candidate.ActionId))
					{
						return false;
					}

					ActionCommand command;

					try
					{
						if (!SocialActionRequest.TryRestoreSnapshot(candidate.SocialRequest, out SocialActionRequest socialRequest)
							|| !FoodPurchaseRequest.TryRestoreSnapshot(candidate.PurchaseRequest, out FoodPurchaseRequest purchaseRequest))
						{
							return false;
						}

						if (socialRequest == null)
						{
							if (SocialActionHandler.IsSocialActionId(candidate.ActionId))
							{
								return false;
							}

							command = new ActionCommand(saved.ActorId, candidate.TargetId, candidate.SlotId, candidate.ActionId, purchaseRequest);
						}
						else if (SocialActionHandler.IsConversationActionId(candidate.ActionId))
						{
							command = SocialActionHandler.CreateConversationCommand(saved.ActorId, candidate.ActionId, socialRequest);
						}
						else if (candidate.ActionId == SocialActionHandler.SendMessageActionId)
						{
							command = SocialActionHandler.CreateMessageCommand(saved.ActorId, candidate.SlotId, socialRequest);
						}
						else
						{
							return false;
						}

						if (command.TargetId != candidate.TargetId || command.SlotId != candidate.SlotId)
						{
							return false;
						}
					}
					catch (ArgumentException)
					{
						return false;
					}

					UtilityCandidateEvaluation evaluation = new UtilityCandidateEvaluation(
						command,
						candidate.IsEligible,
						candidate.Rejection,
						NpcUtilitySnapshotValue.Decode(candidate.NeedFit),
						NpcUtilitySnapshotValue.Decode(candidate.GoalProgress),
						NpcUtilitySnapshotValue.Decode(candidate.SchedulePressure),
						NpcUtilitySnapshotValue.Decode(candidate.TraitBias),
						NpcUtilitySnapshotValue.Decode(candidate.SocialFit),
						NpcUtilitySnapshotValue.Decode(candidate.Emotion),
						NpcUtilitySnapshotValue.Decode(candidate.TimeCost),
						NpcUtilitySnapshotValue.Decode(candidate.RepetitionPenalty),
						NpcUtilitySnapshotValue.Decode(candidate.Risk),
						NpcUtilitySnapshotValue.Decode(candidate.TieBreakNoise),
						NpcUtilitySnapshotValue.Decode(candidate.Score));
					candidates.Add(evaluation);

					if (index == saved.SelectedCandidateIndex)
					{
						selected = evaluation;
					}
				}

				if (selected == null && saved.IdleReason == UtilityIdleReason.None
					|| selected != null && (!selected.IsEligible || saved.IdleReason != UtilityIdleReason.None))
				{
					return false;
				}

				restored.Add(saved.ActorId, new UtilityDecision(selected, saved.IdleReason, candidates, saved.GameTick));
			}

			_lastDecisions.Clear();

			foreach (KeyValuePair<string, UtilityDecision> entry in restored)
			{
				_lastDecisions.Add(entry.Key, entry.Value);
			}

			return true;
		}

		private List<PendingCandidate> FindCandidates(Character actor)
		{
			List<PendingCandidate> candidates = new List<PendingCandidate>();

			foreach (WorldObject worldObject in _objects.All)
			{
				ItemDefinition item = _catalog.TryGetItem(worldObject.DefinitionId, out ItemDefinition foundItem) ? foundItem : null;

				if (item == null)
				{
					continue;
				}

				IReadOnlyList<ActionDefinition> definitions = _catalog.GetAvailableActionsForItem(item.Id, _edition);
				List<ActionDefinition> orderedDefinitions = new List<ActionDefinition>(definitions);
				orderedDefinitions.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

				List<string> slotIds = new List<string>(worldObject.SlotIds);
				slotIds.Sort(StringComparer.Ordinal);

				foreach (ActionDefinition definition in orderedDefinitions)
				{
					if (SocialActionHandler.IsSocialActionId(definition.Id))
					{
						continue;
					}

					foreach (string slotId in slotIds)
					{
						ActionCommand command = new ActionCommand(actor.Id, worldObject.InstanceId, slotId, definition.Id);
						UtilityCandidateRejection rejection = CheckCandidate(actor, worldObject, definition, command);
						IReadOnlyList<ActionEffect> effects = null;

						if (rejection == UtilityCandidateRejection.None)
						{
							effects = _utilityEffectsOf?.Invoke(command);

							if (effects == null && !ActionEffectParser.TryParse(definition.EffectHint, _foodValueOf?.Invoke(command), out effects))
							{
								rejection = UtilityCandidateRejection.ActionUnavailable;
							}
						}

						int durationTicks = definition.Minutes;

						if (rejection == UtilityCandidateRejection.None && FoodActionHandler.IsFoodActionId(definition.Id))
						{
							int? plannedDuration = _durationOf?.Invoke(command);

							if (!plannedDuration.HasValue || plannedDuration.Value <= 0)
							{
								rejection = UtilityCandidateRejection.ActionUnavailable;
							}
							else
							{
								durationTicks = plannedDuration.Value;
							}
						}

						int travelTicks = 0;

						if (rejection == UtilityCandidateRejection.None && _travelRouteProvider != null)
						{
							if (!actor.State.HasPosition || !worldObject.HasApproachPosition
								|| !_travelRouteProvider.TryCreateRoute(
									actor.Id,
									actor.State.Position,
									worldObject.ApproachPosition,
									out TravelRoute route)
								|| route == null || route.DurationTicks == int.MaxValue)
							{
								rejection = UtilityCandidateRejection.ActionUnavailable;
							}
							else
							{
								travelTicks = route.DurationTicks;
							}
						}

						if (rejection == UtilityCandidateRejection.None && durationTicks > int.MaxValue - travelTicks)
						{
							rejection = UtilityCandidateRejection.ActionUnavailable;
						}

						candidates.Add(new PendingCandidate(command, definition, effects, rejection, durationTicks, travelTicks));
					}
				}
			}

			AddShoppingCandidates(actor, candidates);

			foreach (ActionCommand command in _actions.GetAutonomousSocialCandidates(actor.Id))
			{
				if (!_catalog.TryGetAction(command.ActionId, out ActionDefinition definition))
				{
					continue;
				}

				UtilityCandidateRejection rejection = CheckSocialCandidate(actor, definition, command);
				IReadOnlyList<ActionEffect> effects = null;

				if (rejection == UtilityCandidateRejection.None)
				{
					effects = _utilityEffectsOf?.Invoke(command);

					if (effects == null && !_actions.TryGetSocialEffects(command, out effects))
					{
						rejection = UtilityCandidateRejection.ActionUnavailable;
					}
				}

				int travelTicks = 0;

				if (rejection == UtilityCandidateRejection.None && !_actions.TryGetTravelTicks(command, out travelTicks))
				{
					rejection = UtilityCandidateRejection.ActionUnavailable;
				}

				int durationTicks = definition.Minutes;

				if (rejection == UtilityCandidateRejection.None
					&& (durationTicks <= 0 || durationTicks > int.MaxValue - travelTicks))
				{
					rejection = UtilityCandidateRejection.ActionUnavailable;
				}

				candidates.Add(new PendingCandidate(command, definition, effects, rejection, durationTicks, travelTicks));
			}

			return candidates;
		}

		private void AddShoppingCandidates(Character actor, List<PendingCandidate> candidates)
		{
			if (_foodShopping == null
				|| !_catalog.TryGetAction(FoodPurchaseRequest.ActionId, out ActionDefinition definition) || !definition.IsPlayableIn(_edition))
			{
				return;
			}

			foreach (ActionCommand command in _foodShopping.CommandsFor(actor))
			{
				UtilityCandidateRejection rejection = CheckCandidate(actor, _objects.Get(command.TargetId), definition, command);
				int travelTicks = 0;

				if (rejection == UtilityCandidateRejection.None
					&& (!_actions.TryGetTravelTicks(command, out travelTicks) || definition.Minutes > int.MaxValue - travelTicks))
				{
					rejection = UtilityCandidateRejection.ActionUnavailable;
				}

				candidates.Add(new PendingCandidate(command, definition, ActionEffectParser.Parse("none"), rejection, definition.Minutes, travelTicks));
			}
		}

		private UtilityCandidateRejection CheckSocialCandidate(Character actor, ActionDefinition definition, ActionCommand command)
		{
			if (definition.RequiredFundsMinorUnits > 0
				&& (!_ledger.HasAccount(actor.AccountId)
					|| _ledger.BalanceOf(actor.AccountId).MinorUnits < definition.RequiredFundsMinorUnits))
			{
				return UtilityCandidateRejection.InsufficientFunds;
			}

			ActionFailure failure = _actions.Validate(command);

			if (failure == ActionFailure.SlotOccupied || failure == ActionFailure.UnknownSlot || failure == ActionFailure.UnknownTarget)
			{
				return UtilityCandidateRejection.SlotUnavailable;
			}

			return failure == ActionFailure.None ? UtilityCandidateRejection.None : UtilityCandidateRejection.ActionUnavailable;
		}

		private UtilityCandidateRejection CheckCandidate(Character actor, WorldObject worldObject, ActionDefinition definition, ActionCommand command)
		{
			if (definition.Id == FoodActionHandler.StoreFoodActionId || definition.Id == FoodActionHandler.WashDishesActionId)
			{
				return UtilityCandidateRejection.ActionUnavailable;
			}

			if (!worldObject.IsAccessible)
			{
				return UtilityCandidateRejection.Inaccessible;
			}

			if (definition.RequiredFundsMinorUnits > _ledger.BalanceOf(actor.AccountId).MinorUnits)
			{
				return UtilityCandidateRejection.InsufficientFunds;
			}

			ActionFailure failure = _actions.Validate(command);

			if (failure == ActionFailure.SlotOccupied || failure == ActionFailure.UnknownSlot || failure == ActionFailure.UnknownTarget)
			{
				return UtilityCandidateRejection.SlotUnavailable;
			}

			return failure == ActionFailure.None ? UtilityCandidateRejection.None : UtilityCandidateRejection.ActionUnavailable;
		}

		private void Score(Character actor, PendingCandidate candidate, long currentTick, int minimumMinutes, int maximumMinutes, decimal totalWeight)
		{
			candidate.NeedFit = ScoreNeeds(actor.Needs, candidate.Effects);
			decimal obligationPressure = ScoreSchedule(actor.State, candidate.TotalDurationTicks, currentTick);
			decimal routinePressure = NpcRoutineSchedule.Score(actor, candidate.Definition.Id, candidate.Effects, currentTick);
			candidate.SchedulePressure = CombineSchedulePressure(actor.State.HasNextObligation, obligationPressure, routinePressure);
			candidate.TraitBias = HasTrait(actor, candidate.Definition.PreferredTraitId) ? 1m : 0m;
			candidate.SocialFit = _actions.SocialFitOf(candidate.Command);

			if (routinePressure > 0m && HasTrait(actor, NpcRoutineSchedule.ReliableTraitId))
			{
				candidate.TraitBias = Math.Max(candidate.TraitBias, NpcRoutineSchedule.ReliableTraitBias);
			}

			candidate.TimeCost = maximumMinutes == minimumMinutes
				? 0m
				: (decimal)(candidate.TotalDurationTicks - minimumMinutes) / (maximumMinutes - minimumMinutes);
			candidate.RepetitionPenalty = IsRecentRepeat(actor.State, candidate.Definition.Id, currentTick) ? 1m : 0m;
			candidate.Score = (
				candidate.NeedFit * _weights.Need
				+ candidate.SchedulePressure * _weights.Schedule
				+ candidate.TraitBias * _weights.Trait
				+ candidate.SocialFit * _weights.Social
				- candidate.TimeCost * _weights.Time
				- candidate.RepetitionPenalty * _weights.Repetition) / totalWeight;
		}

		private static decimal ScoreNeeds(NeedsState needs, IReadOnlyList<ActionEffect> effects)
		{
			decimal score = 0m;

			if (effects == null)
			{
				return score;
			}

			foreach (ActionEffect effect in effects)
			{
				if (effect.Kind != ActionEffectKind.Need)
				{
					continue;
				}

				decimal current = needs.PointsOf(effect.Need);
				decimal urgency = (100m - current) / 100m;
				decimal boundedChange = effect.Amount >= 0m
					? Math.Min(effect.Amount, 100m - current)
					: Math.Max(effect.Amount, -current);
				score += boundedChange / 100m * urgency;
			}

			return Math.Max(-1m, Math.Min(1m, score));
		}

		private static decimal CombineSchedulePressure(bool hasObligation, decimal obligationPressure, decimal routinePressure)
		{
			if (routinePressure == 0m)
			{
				return obligationPressure;
			}

			if (!hasObligation)
			{
				return routinePressure;
			}

			return (obligationPressure + routinePressure) / 2m;
		}

		private static decimal ScoreSchedule(CharacterState state, int durationTicks, long currentTick)
		{
			if (!state.HasNextObligation)
			{
				return 0m;
			}

			long remaining = state.NextObligationTick - currentTick;

			if (remaining <= 0)
			{
				return -1m;
			}

			if (durationTicks <= remaining)
			{
				return 1m - (decimal)durationTicks / remaining;
			}

			return -Math.Min(1m, (decimal)(durationTicks - remaining) / durationTicks);
		}

		private bool IsRecentRepeat(CharacterState state, string actionId, long currentTick)
		{
			return _repetitionCooldownTicks > 0
				&& state.HasAutonomyAction
				&& state.LastAutonomyActionId == actionId
				&& currentTick >= state.LastAutonomyActionTick
				&& currentTick - state.LastAutonomyActionTick < _repetitionCooldownTicks;
		}

		private static bool HasTrait(Character actor, string traitId)
		{
			if (string.IsNullOrWhiteSpace(traitId))
			{
				return false;
			}

			foreach (string actorTraitId in actor.Definition.Traits)
			{
				if (actorTraitId == traitId)
				{
					return true;
				}
			}

			return false;
		}

		private PendingCandidate FindPreviousChoice(Character actor, IReadOnlyList<PendingCandidate> candidates, decimal bestScore, decimal totalWeight)
		{
			if (!actor.State.HasAutonomyAction)
			{
				return null;
			}

			decimal switchMargin = CloseChoiceBand(totalWeight);

			foreach (PendingCandidate candidate in candidates)
			{
				decimal scoreWithoutRepetition = candidate.Score + candidate.RepetitionPenalty * _weights.Repetition / totalWeight;

				if (candidate.Definition.Id == actor.State.LastAutonomyActionId
					&& candidate.Command.TargetId == actor.State.LastAutonomyTargetId
					&& candidate.Command.SlotId == actor.State.LastAutonomySlotId
					&& scoreWithoutRepetition > 0m
					&& bestScore - scoreWithoutRepetition <= switchMargin)
				{
					return candidate;
				}
			}

			return null;
		}

		private PendingCandidate SelectTie(string actorId, IReadOnlyList<PendingCandidate> tied)
		{
			if (tied.Count == 1)
			{
				return tied[0];
			}

			NpcRandomStream stream = _randomStreams.ForActor(actorId);
			PendingCandidate selected = null;
			decimal highestNoise = decimal.MinValue;

			foreach (PendingCandidate candidate in tied)
			{
				candidate.TieBreakNoise = stream.NextUnit();

				if (candidate.TieBreakNoise > highestNoise)
				{
					highestNoise = candidate.TieBreakNoise;
					selected = candidate;
				}
			}

			return selected;
		}

		private decimal CloseChoiceBand(decimal totalWeight)
		{
			return CloseChoiceNeedShare * _weights.Need / totalWeight;
		}

		private decimal TotalWeight()
		{
			return _weights.Need + _weights.Goal + _weights.Schedule + _weights.Trait + _weights.Social
				+ _weights.Emotion + _weights.Time + _weights.Repetition + _weights.Risk;
		}

		private UtilityDecision Remember(string actorId, UtilityDecision decision)
		{
			_lastDecisions[actorId] = decision;

			return decision;
		}

		private static UtilityDecision CreateDecision(
			PendingCandidate selected,
			UtilityIdleReason idleReason,
			IReadOnlyList<PendingCandidate> pending,
			long gameTick)
		{
			List<UtilityCandidateEvaluation> candidates = new List<UtilityCandidateEvaluation>();

			foreach (PendingCandidate candidate in pending)
			{
				candidates.Add(new UtilityCandidateEvaluation(
					candidate.Command,
					candidate.Rejection == UtilityCandidateRejection.None,
					candidate.Rejection,
					candidate.NeedFit,
					0m,
					candidate.SchedulePressure,
					candidate.TraitBias,
					candidate.SocialFit,
					0m,
					candidate.TimeCost,
					candidate.RepetitionPenalty,
					0m,
					candidate.TieBreakNoise,
					candidate.Score));
			}

			UtilityCandidateEvaluation selectedResult = null;

			if (selected != null)
			{
				foreach (UtilityCandidateEvaluation candidate in candidates)
				{
					if (candidate.Command.Equals(selected.Command))
					{
						selectedResult = candidate;
						break;
					}
				}
			}

			return new UtilityDecision(selectedResult, idleReason, candidates, gameTick);
		}

		private sealed class PendingCandidate
		{
			public PendingCandidate(
				ActionCommand command,
				ActionDefinition definition,
				IReadOnlyList<ActionEffect> effects,
				UtilityCandidateRejection rejection,
				int durationTicks,
				int travelTicks)
			{
				Command = command;
				Definition = definition;
				Effects = effects;
				Rejection = rejection;
				DurationTicks = durationTicks;
				TravelTicks = travelTicks;
			}

			public ActionCommand Command { get; }

			public ActionDefinition Definition { get; }

			public IReadOnlyList<ActionEffect> Effects { get; }

			public UtilityCandidateRejection Rejection { get; }

			public int DurationTicks { get; }

			public int TravelTicks { get; }

			public int TotalDurationTicks => DurationTicks + TravelTicks;

			public decimal NeedFit { get; set; }

			public decimal SchedulePressure { get; set; }

			public decimal TraitBias { get; set; }

			public decimal SocialFit { get; set; }

			public decimal TimeCost { get; set; }

			public decimal RepetitionPenalty { get; set; }

			public decimal TieBreakNoise { get; set; }

			public decimal Score { get; set; }
		}
	}
}