using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Actions
{
	public delegate bool NeedActionChooser(string actorId, NeedSuggestion suggestion, out ActionCommand command);
	public delegate bool AutonomousActionChooser(string actorId, long queueTick, out ActionCommand command, out long gameTick);

	public readonly struct EnqueueResult
	{
		public EnqueueResult(int itemId, ActionFailure failure)
		{
			ItemId = itemId;
			Failure = failure;
		}

		public int ItemId { get; }

		public ActionFailure Failure { get; }

		public bool Accepted => ItemId > 0;
	}

	public sealed class ActionQueueService
	{
		private readonly ActionService _service;
		private readonly Func<ActionCommand, bool> _isTargetAvailable;
		private readonly CharacterRegistry _characters;
		private readonly NeedActionChooser _chooser;
		private readonly AutonomousActionChooser _autonomousChooser;
		private readonly int _autonomyCooldownTicks;
		private readonly SortedDictionary<string, ActorQueue> _actors = new SortedDictionary<string, ActorQueue>(StringComparer.Ordinal);

		private int _nextId;
		private long _time;

		public ActionQueueService(
			ActionService service,
			CharacterRegistry characters,
			Func<ActionCommand, bool> isTargetAvailable,
			int autonomyCooldownTicks,
			NeedActionChooser chooser = null,
			AutonomousActionChooser autonomousChooser = null)
		{
			if (autonomyCooldownTicks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(autonomyCooldownTicks), "Autonomy cooldown must not be negative.");
			}


			_service = service ?? throw new ArgumentNullException(nameof(service));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_isTargetAvailable = isTargetAvailable ?? throw new ArgumentNullException(nameof(isTargetAvailable));
			_autonomyCooldownTicks = autonomyCooldownTicks;
			_chooser = chooser;
			_autonomousChooser = autonomousChooser;
			_service.ExecutionChanged += OnExecutionChanged;
		}

		public event Action<QueueChange> Changed;

		public void SetMode(string actorId, AutonomyMode mode)
		{
			if (!Enum.IsDefined(typeof(AutonomyMode), mode))
			{
				throw new ArgumentOutOfRangeException(nameof(mode), "Unknown autonomy mode.");
			}

			Actor(actorId).Mode = mode;
		}

		public IReadOnlyList<QueuedAction> QueueOf(string actorId)
		{
			if (!_characters.Contains(actorId))
			{
				throw new KeyNotFoundException("Character '" + actorId + "' is not registered.");
			}

			return _actors.TryGetValue(actorId, out ActorQueue actor) ? actor.Pending : Array.Empty<QueuedAction>();
		}

		public QueueSource CurrentSourceOf(string actorId)
		{
			return _actors.TryGetValue(actorId, out ActorQueue actor) ? actor.CurrentSource : QueueSource.Player;
		}

		public int CurrentItemIdOf(string actorId, string executionId)
		{
			return _actors.TryGetValue(actorId, out ActorQueue actor) && actor.CurrentExecutionId == executionId
				? actor.CurrentItemId : 0;
		}

		public ActionQueueSnapshot CaptureSnapshot()
		{
			List<string> actorIds = new List<string>(_actors.Keys);
			actorIds.Sort(StringComparer.Ordinal);
			List<QueueActorSnapshot> actors = new List<QueueActorSnapshot>();

			foreach (string actorId in actorIds)
			{
				ActorQueue actor = _actors[actorId];
				List<QueuedActionSnapshot> items = new List<QueuedActionSnapshot>();

				foreach (QueuedAction item in actor.Items)
				{
					ActionReservationSnapshot[] reservations = CaptureReservations(item.Command);

					items.Add(new QueuedActionSnapshot
					{
						Id = item.Id,
						ActorId = item.Command.ActorId,
						TargetId = item.Command.TargetId,
						SlotId = item.Command.SlotId,
						Reservations = reservations,
						ActionId = item.Command.ActionId,
						PurchaseRequest = item.Command.PurchaseRequest?.CaptureSnapshot(),
						SocialRequest = item.Command.SocialRequest?.CaptureSnapshot(),
						RecipeId = item.Command.RecipeId,
						Light = item.Command.Light,
						Source = item.Source,
						SlotWaitStartedAtTick = item.SlotWaitStartedAtTick
					});
				}

				List<NeedSuggestion> warned = new List<NeedSuggestion>(actor.Warned);
				warned.Sort();
				List<AutonomyCooldownSnapshot> cooldowns = new List<AutonomyCooldownSnapshot>();

				foreach (KeyValuePair<NeedSuggestion, long> cooldown in actor.LastAutonomyTick)
				{
					cooldowns.Add(new AutonomyCooldownSnapshot { Suggestion = cooldown.Key, Tick = cooldown.Value });
				}

				cooldowns.Sort((left, right) => left.Suggestion.CompareTo(right.Suggestion));
				actors.Add(new QueueActorSnapshot
				{
					ActorId = actorId,
					Mode = actor.Mode,
					CurrentSource = actor.CurrentSource,
					Items = items.ToArray(),
					Warned = warned.ToArray(),
					Cooldowns = cooldowns.ToArray()
				});
			}

			return new ActionQueueSnapshot { Time = _time, NextId = _nextId, Actors = actors.ToArray() };
		}

		public bool TryRestoreSnapshot(ActionQueueSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Actors == null || snapshot.Time < 0 || snapshot.NextId < 0
				|| _actors.Count > 0 || _time != 0 || _nextId != 0)
			{
				return false;
			}

			Dictionary<string, ActorQueue> restored = new Dictionary<string, ActorQueue>(StringComparer.Ordinal);
			HashSet<int> itemIds = new HashSet<int>();
			int highestItemId = 0;

			foreach (QueueActorSnapshot savedActor in snapshot.Actors)
			{
				if (savedActor == null || !_characters.Contains(savedActor.ActorId)
					|| !Enum.IsDefined(typeof(AutonomyMode), savedActor.Mode)
					|| !Enum.IsDefined(typeof(QueueSource), savedActor.CurrentSource)
					|| savedActor.Items == null || savedActor.Warned == null || savedActor.Cooldowns == null
					|| restored.ContainsKey(savedActor.ActorId))
				{
					return false;
				}

				ActorQueue actor = new ActorQueue { Mode = savedActor.Mode, CurrentSource = savedActor.CurrentSource };

				foreach (NeedSuggestion suggestion in savedActor.Warned)
				{
					if (!Enum.IsDefined(typeof(NeedSuggestion), suggestion) || !actor.Warned.Add(suggestion))
					{
						return false;
					}
				}

				foreach (AutonomyCooldownSnapshot cooldown in savedActor.Cooldowns)
				{
					if (cooldown == null || !Enum.IsDefined(typeof(NeedSuggestion), cooldown.Suggestion)
						|| cooldown.Tick < 0 || cooldown.Tick > snapshot.Time || actor.LastAutonomyTick.ContainsKey(cooldown.Suggestion))
					{
						return false;
					}

					actor.LastAutonomyTick.Add(cooldown.Suggestion, cooldown.Tick);
				}

				foreach (QueuedActionSnapshot savedItem in savedActor.Items)
				{
					if (savedItem == null || savedItem.Id <= 0 || savedItem.Id > snapshot.NextId || !itemIds.Add(savedItem.Id)
						|| savedItem.ActorId != savedActor.ActorId || !Enum.IsDefined(typeof(QueueSource), savedItem.Source)
						|| savedItem.SlotWaitStartedAtTick < 0 || savedItem.SlotWaitStartedAtTick > snapshot.Time)
					{
						return false;
					}

					if (!TryCreateCommand(savedItem, out ActionCommand command))
					{
						return false;
					}

					actor.Items.Add(new QueuedAction(savedItem.Id, command, savedItem.Source, savedItem.SlotWaitStartedAtTick));

					highestItemId = Math.Max(highestItemId, savedItem.Id);
				}

				restored.Add(savedActor.ActorId, actor);
			}

			if (snapshot.NextId < highestItemId)
			{
				return false;
			}

			foreach (KeyValuePair<string, ActorQueue> actor in restored)
			{
				_actors.Add(actor.Key, actor.Value);
			}

			_time = snapshot.Time;
			_nextId = snapshot.NextId;

			return true;
		}

		public EnqueueResult Enqueue(ActionCommand command, QueueSource source = QueueSource.Player)
		{
			ActionFailure failure = _service.Validate(command);

			if (failure != ActionFailure.None && failure != ActionFailure.SlotOccupied)
			{
				return new EnqueueResult(0, failure);
			}

			ActorQueue actor = Actor(command.ActorId);
			QueuedAction item = new QueuedAction(++_nextId, command, source);
			actor.Items.Insert(source == QueueSource.Player ? actor.PlayerCount : actor.Items.Count, item);
			Publish(QueueChangeKind.Added, command.ActorId, item.Id, source);

			if (source == QueueSource.Player && actor.CurrentSource == QueueSource.Autonomy && _service.CurrentOf(command.ActorId) != null)
			{
				InterruptCurrent(command.ActorId, QueueInterruptReason.PlayerPriority);
			}

			return new EnqueueResult(item.Id, ActionFailure.None);
		}

		public bool Remove(string actorId, int itemId)
		{
			ActorQueue actor = Actor(actorId);
			int index = actor.IndexOf(itemId);

			if (index < 0)
			{
				return false;
			}

			QueuedAction item = actor.Items[index];
			actor.Items.RemoveAt(index);
			Publish(QueueChangeKind.Removed, actorId, itemId, item.Source);

			return true;
		}

		public int Clear(string actorId)
		{
			ActorQueue actor = Actor(actorId);
			List<QueuedAction> removed = new List<QueuedAction>(actor.Items);
			actor.Items.Clear();

			foreach (QueuedAction item in removed)
			{
				Publish(QueueChangeKind.Removed, actorId, item.Id, item.Source);
			}

			return removed.Count;
		}

		public bool Move(string actorId, int itemId, int newIndex)
		{
			ActorQueue actor = Actor(actorId);
			int index = actor.IndexOf(itemId);

			if (index < 0)
			{
				return false;
			}

			QueuedAction item = actor.Items[index];
			int first = item.Source == QueueSource.Player ? 0 : actor.PlayerCount;
			int last = item.Source == QueueSource.Player ? actor.PlayerCount - 1 : actor.Items.Count - 1;
			int target = Math.Max(first, Math.Min(last, newIndex));

			if (target == index)
			{
				return false;
			}

			actor.Items.RemoveAt(index);
			actor.Items.Insert(target, item);
			Publish(QueueChangeKind.Moved, actorId, itemId, item.Source);

			return true;
		}

		public bool Replace(string actorId, int itemId, ActionCommand command)
		{
			if (command.ActorId != actorId)
			{
				throw new ArgumentException("The replacement belongs to another actor.", nameof(command));
			}

			ActorQueue actor = Actor(actorId);
			int index = actor.IndexOf(itemId);

			if (index < 0)
			{
				return false;
			}

			ActionFailure failure = _service.Validate(command);

			if (failure != ActionFailure.None && failure != ActionFailure.SlotOccupied)
			{
				return false;
			}

			QueueSource source = actor.Items[index].Source;
			actor.Items[index] = new QueuedAction(itemId, command, source);
			Publish(QueueChangeKind.Replaced, actorId, itemId, source);

			return true;
		}

		public bool CancelCurrent(string actorId)
		{
			return _service.Cancel(actorId);
		}

		public SubmitResult ReplaceCurrent(ActionCommand command)
		{
			return ReplaceCurrent(command, 0);
		}

		public SubmitResult RunPendingNow(string actorId, int itemId)
		{
			ActorQueue actor = Actor(actorId);
			int index = actor.IndexOf(itemId);

			if (index < 0 || actor.Items[index].Source != QueueSource.Player)
			{
				return new SubmitResult(null, ActionFailure.Unavailable);
			}

			SubmitResult result = ReplaceCurrent(actor.Items[index].Command, itemId);

			if (result.Started)
			{
				Remove(actorId, itemId);
			}

			return result;
		}

		private SubmitResult ReplaceCurrent(ActionCommand command, int itemId)
		{
			bool wasRunning = _service.CurrentOf(command.ActorId) != null;
			SubmitResult result = _service.Submit(command);

			if (result.Started)
			{
				ActorQueue actor = Actor(command.ActorId);
				actor.CurrentSource = QueueSource.Player;
				actor.CurrentItemId = itemId;
				actor.CurrentExecutionId = result.Execution.ExecutionId;

				if (wasRunning)
				{
					Publish(QueueChangeKind.CurrentInterrupted, command.ActorId, itemId, QueueSource.Player, QueueInterruptReason.ExplicitReplace);
				}
			}

			return result;
		}

		public bool InterruptForCriticalNeed(string actorId)
		{
			if (_chooser == null && _autonomousChooser == null)
			{
				return false;
			}

			foreach (NeedSuggestion suggestion in _characters.Get(actorId).Needs.Suggestions())
			{
				long gameTick = _time;
				bool hasCommand = _autonomousChooser != null
					? _autonomousChooser(actorId, _time, out ActionCommand command, out gameTick)
					: _chooser(actorId, suggestion, out command);

				if (hasCommand)
				{
					if (command.ActorId != actorId)
					{
						continue;
					}

					ActionExecution current = _service.CurrentOf(actorId);

					if (current != null && SameCommand(current.Command, command))
					{
						return false;
					}

					bool wasRunning = _service.CurrentOf(actorId) != null;
					SubmitResult result = _service.Submit(command);

					if (result.Started)
					{
						ActorQueue actor = Actor(actorId);
						actor.CurrentSource = QueueSource.Autonomy;
						actor.CurrentItemId = 0;
						actor.CurrentExecutionId = result.Execution.ExecutionId;
						_characters.Get(actorId).State.RecordAutonomyAction(command.ActionId, command.TargetId, command.SlotId, gameTick);
						_characters.Get(actorId).State.RecordAutonomyEvaluation(_time);

						if (wasRunning)
						{
							Publish(QueueChangeKind.CurrentInterrupted, actorId, 0, QueueSource.Autonomy, QueueInterruptReason.CriticalNeed, suggestion);
						}

						Publish(QueueChangeKind.Started, actorId, 0, QueueSource.Autonomy);

						return true;
					}
				}
			}

			return false;
		}

		public void Advance(int ticks)
		{
			if (ticks <= 0)
			{
				return;
			}

			_time += ticks;

			IReadOnlyList<Character> characters = _characters.All;

			for (int index = 0; index < characters.Count; index++)
			{
				string actorId = characters[index].Id;
				ActorQueue actor = Actor(actorId);
				EvaluateNeeds(characters[index], actor);
				StartNext(actorId, actor);
			}
		}

		private void EvaluateNeeds(Character character, ActorQueue actor)
		{
			string actorId = character.Id;
			IReadOnlyList<NeedSuggestion> suggestions = character.Needs.Suggestions();
			actor.Warned.RemoveWhere(warned => !Contains(suggestions, warned));

			foreach (NeedSuggestion suggestion in suggestions)
			{
				if (actor.Warned.Add(suggestion))
				{
					Publish(QueueChangeKind.CriticalNeed, actorId, 0, QueueSource.Autonomy, QueueInterruptReason.None, suggestion);
				}
			}

			if (actor.Mode != AutonomyMode.BasicNeeds || actor.PlayerCount > 0 || actor.Items.Count > 0)
			{
				return;
			}

			if (_service.CurrentOf(actorId) != null)
			{
				if (actor.CurrentSource == QueueSource.Autonomy && suggestions.Count > 0)
				{
					InterruptForCriticalNeed(actorId);
				}

				return;
			}

			if (_autonomousChooser != null)
			{
				if (character.State.HasAutonomyEvaluation && _time - character.State.LastAutonomyEvaluationTick < _autonomyCooldownTicks)
				{
					return;
				}

				character.State.RecordAutonomyEvaluation(_time);

				if (_autonomousChooser(actorId, _time, out ActionCommand autonomousCommand, out long gameTick))
				{
					EnqueueResult result = Enqueue(autonomousCommand, QueueSource.Autonomy);

					if (result.Accepted)
					{
						character.State.RecordAutonomyAction(autonomousCommand.ActionId, autonomousCommand.TargetId, autonomousCommand.SlotId, gameTick);
					}
				}

				return;
			}

			if (_chooser == null)
			{
				return;
			}

			foreach (NeedSuggestion suggestion in suggestions)
			{
				if (actor.LastAutonomyTick.TryGetValue(suggestion, out long last) && _time - last < _autonomyCooldownTicks)
				{
					continue;
				}

				if (_chooser(actorId, suggestion, out ActionCommand command))
				{
					actor.LastAutonomyTick[suggestion] = _time;
					Enqueue(command, QueueSource.Autonomy);

					return;
				}
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution.Stage == ActionStage.Finished && _characters.TryGet(execution.Command.ActorId, out Character character))
			{
				character.State.ResetAutonomyEvaluation();
			}
		}

		private void StartNext(string actorId, ActorQueue actor)
		{
			while (actor.Items.Count > 0 && _service.CurrentOf(actorId) == null)
			{
				QueuedAction item = actor.Items[0];

				if (!_isTargetAvailable(item.Command))
				{
					actor.Items.RemoveAt(0);
					Publish(QueueChangeKind.Skipped, actorId, item.Id, item.Source, QueueInterruptReason.None, default, QueueSkipReason.TargetUnavailable);

					continue;
				}

				SubmitResult result = _service.Submit(item.Command);

				if (result.Started)
				{
					actor.Items.RemoveAt(0);
					actor.CurrentSource = item.Source;
					actor.CurrentItemId = item.Id;
					actor.CurrentExecutionId = result.Execution.ExecutionId;
					Publish(QueueChangeKind.Started, actorId, item.Id, item.Source);

					return;
				}

				if (result.Failure == ActionFailure.SlotOccupied)
				{
					bool firstWaitTick = item.SlotWaitStartedAtTick == 0;
					long waitStartedAtTick = firstWaitTick ? _time : item.SlotWaitStartedAtTick;

					if (firstWaitTick)
					{
						item = new QueuedAction(item.Id, item.Command, item.Source, waitStartedAtTick);
						actor.Items[0] = item;
					}

					if (firstWaitTick && item.Source == QueueSource.Autonomy
						&& TryChooseAlternative(actorId, out ActionCommand alternative, out long gameTick)
						&& !SameCommand(item.Command, alternative))
					{
						item = new QueuedAction(item.Id, alternative, item.Source, waitStartedAtTick);
						actor.Items[0] = item;
						_characters.Get(actorId).State.RecordAutonomyAction(alternative.ActionId, alternative.TargetId, alternative.SlotId, gameTick);
						_characters.Get(actorId).State.RecordAutonomyEvaluation(_time);
						Publish(QueueChangeKind.Replaced, actorId, item.Id, item.Source);

						result = _service.Submit(alternative);

						if (result.Started)
						{
							actor.Items.RemoveAt(0);
							actor.CurrentSource = item.Source;
							actor.CurrentItemId = item.Id;
							actor.CurrentExecutionId = result.Execution.ExecutionId;
							Publish(QueueChangeKind.Started, actorId, item.Id, item.Source);

							return;
						}

						if (result.Failure == ActionFailure.SlotOccupied)
						{
							break;
						}
					}

					if (result.Failure == ActionFailure.SlotOccupied)
					{
						if (_time - item.SlotWaitStartedAtTick >= _service.ApproachTimeoutTicks)
						{
							actor.Items.RemoveAt(0);
							Publish(QueueChangeKind.Skipped, actorId, item.Id, item.Source, QueueInterruptReason.None, default, QueueSkipReason.SlotOccupied);

							continue;
						}

						break;
					}
				}

				actor.Items.RemoveAt(0);

				Publish(QueueChangeKind.Skipped, actorId, item.Id, item.Source, QueueInterruptReason.None, default, SkipReasonFor(result.Failure));
			}
		}

		private static QueueSkipReason SkipReasonFor(ActionFailure failure)
		{
			switch (failure)
			{
				case ActionFailure.SlotOccupied:
					return QueueSkipReason.SlotOccupied;
				case ActionFailure.UnknownTarget:
				case ActionFailure.UnknownSlot:
					return QueueSkipReason.TargetUnavailable;
				case ActionFailure.TooTired:
					return QueueSkipReason.TooTired;
				case ActionFailure.TooHungry:
					return QueueSkipReason.TooHungry;
				default:
					return QueueSkipReason.Rejected;
			}
		}

		private bool TryChooseAlternative(string actorId, out ActionCommand command, out long gameTick)
		{
			command = default;
			gameTick = _time;

			if (_autonomousChooser == null || !_autonomousChooser(actorId, _time, out command, out gameTick)
				|| command.ActorId != actorId || command.Reservations == null || !_isTargetAvailable(command))
			{
				return false;
			}

			ActionFailure failure = _service.Validate(command);

			return failure == ActionFailure.None || failure == ActionFailure.SlotOccupied;
		}

		private static bool SameCommand(ActionCommand left, ActionCommand right)
		{
			if (left.ActorId != right.ActorId || left.ActionId != right.ActionId
				|| left.Reservations == null || right.Reservations == null
				|| left.Reservations.Count != right.Reservations.Count)
			{
				return false;
			}

			for (int index = 0; index < left.Reservations.Count; index++)
			{
				if (left.Reservations[index].TargetId != right.Reservations[index].TargetId
					|| left.Reservations[index].SlotId != right.Reservations[index].SlotId)
				{
					return false;
				}
			}

			return true;
		}

		private void InterruptCurrent(string actorId, QueueInterruptReason reason)
		{
			_service.Cancel(actorId);
			Publish(QueueChangeKind.CurrentInterrupted, actorId, 0, QueueSource.Player, reason);
		}

		private ActorQueue Actor(string actorId)
		{
			if (!_characters.Contains(actorId))
			{
				throw new KeyNotFoundException("Character '" + actorId + "' is not registered.");
			}

			if (!_actors.TryGetValue(actorId, out ActorQueue actor))
			{
				actor = new ActorQueue();
				_actors.Add(actorId, actor);
			}

			return actor;
		}

		private static bool Contains(IReadOnlyList<NeedSuggestion> suggestions, NeedSuggestion suggestion)
		{
			for (int index = 0; index < suggestions.Count; index++)
			{
				if (suggestions[index] == suggestion)
				{
					return true;
				}
			}

			return false;
		}

		private static ActionReservationSnapshot[] CaptureReservations(ActionCommand command)
		{
			ActionReservationSnapshot[] reservations = new ActionReservationSnapshot[command.Reservations.Count];

			for (int index = 0; index < command.Reservations.Count; index++)
			{
				ActionReservation reservation = command.Reservations[index];
				reservations[index] = new ActionReservationSnapshot { TargetId = reservation.TargetId, SlotId = reservation.SlotId };
			}

			return reservations;
		}

		private static bool TryCreateCommand(QueuedActionSnapshot snapshot, out ActionCommand command)
		{
			command = default;

			try
			{
				if (!FoodPurchaseRequest.TryRestoreSnapshot(snapshot.PurchaseRequest, out FoodPurchaseRequest purchaseRequest))
				{
					return false;
				}

				if (!SocialActionRequest.TryRestoreSnapshot(snapshot.SocialRequest, out SocialActionRequest socialRequest))
				{
					return false;
				}

				if (snapshot.Reservations == null)
				{
					command = new ActionCommand(snapshot.ActorId, new[] { new ActionReservation(snapshot.TargetId, snapshot.SlotId) }, snapshot.ActionId, purchaseRequest, socialRequest, snapshot.RecipeId, snapshot.Light);

					return true;
				}

				if (snapshot.Reservations.Length == 0)
				{
					return false;
				}

				ActionReservation[] reservations = new ActionReservation[snapshot.Reservations.Length];

				for (int index = 0; index < snapshot.Reservations.Length; index++)
				{
					ActionReservationSnapshot saved = snapshot.Reservations[index];

					if (saved == null)
					{
						return false;
					}

					reservations[index] = new ActionReservation(saved.TargetId, saved.SlotId);
				}

				command = new ActionCommand(snapshot.ActorId, reservations, snapshot.ActionId, purchaseRequest, socialRequest, snapshot.RecipeId, snapshot.Light);

				return command.TargetId == snapshot.TargetId && command.SlotId == snapshot.SlotId;
			}
			catch (ArgumentException)
			{
				command = default;

				return false;
			}
		}

		private void Publish(
			QueueChangeKind kind,
			string actorId,
			int itemId,
			QueueSource source,
			QueueInterruptReason interrupt = QueueInterruptReason.None,
			NeedSuggestion suggestion = default,
			QueueSkipReason skip = QueueSkipReason.None)
		{
			Changed?.Invoke(new QueueChange(kind, actorId, itemId, source, skip, interrupt, suggestion));
		}

		private sealed class ActorQueue
		{
			public ActorQueue()
			{
				Pending = Items.AsReadOnly();
			}

			public List<QueuedAction> Items { get; } = new List<QueuedAction>();

			public IReadOnlyList<QueuedAction> Pending { get; }

			public AutonomyMode Mode { get; set; }

			public QueueSource CurrentSource { get; set; }

			public int CurrentItemId { get; set; }

			public string CurrentExecutionId { get; set; }

			public HashSet<NeedSuggestion> Warned { get; } = new HashSet<NeedSuggestion>();

			public Dictionary<NeedSuggestion, long> LastAutonomyTick { get; } = new Dictionary<NeedSuggestion, long>();

			public int PlayerCount
			{
				get
				{
					int count = 0;

					foreach (QueuedAction item in Items)
					{
						if (item.Source == QueueSource.Player)
						{
							count++;
						}
					}

					return count;
				}
			}

			public int IndexOf(int itemId)
			{
				for (int index = 0; index < Items.Count; index++)
				{
					if (Items[index].Id == itemId)
					{
						return index;
					}
				}

				return -1;
			}
		}
	}

	[Serializable]
	public sealed class ActionQueueSnapshot
	{
		public long Time;
		public int NextId;
		public QueueActorSnapshot[] Actors;
	}

	[Serializable]
	public sealed class QueueActorSnapshot
	{
		public string ActorId;
		public AutonomyMode Mode;
		public QueueSource CurrentSource;
		public QueuedActionSnapshot[] Items;
		public NeedSuggestion[] Warned;
		public AutonomyCooldownSnapshot[] Cooldowns;
	}

	[Serializable]
	public sealed class QueuedActionSnapshot
	{
		public int Id;
		public string ActorId;
		public string TargetId;
		public string SlotId;
		public ActionReservationSnapshot[] Reservations;
		public string ActionId;
		public FoodPurchaseRequestSnapshot PurchaseRequest;
		public SocialActionRequestSnapshot SocialRequest;
		public string RecipeId;
		public HomeLightMode Light;
		public QueueSource Source;
		public long SlotWaitStartedAtTick;
	}

	[Serializable]
	public sealed class AutonomyCooldownSnapshot
	{
		public NeedSuggestion Suggestion;
		public long Tick;
	}
}
