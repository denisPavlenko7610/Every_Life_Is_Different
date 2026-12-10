using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;

namespace LifeSim.Gameplay.Characters
{
	public sealed class CharacterState
	{
		private readonly Dictionary<string, int> _skillLevels = new Dictionary<string, int>(StringComparer.Ordinal);
		private readonly ReadOnlyDictionary<string, int> _readOnlySkillLevels;
		private List<string> _plans = new List<string>();
		private ReadOnlyCollection<string> _readOnlyPlans;

		internal CharacterState(string accountId, NeedsState needs)
		{
			if (string.IsNullOrWhiteSpace(accountId))
			{
				throw new ArgumentException("Account id must not be empty.", nameof(accountId));
			}

			AccountId = accountId;
			Needs = needs ?? throw new ArgumentNullException(nameof(needs));
			_readOnlySkillLevels = new ReadOnlyDictionary<string, int>(_skillLevels);
			_readOnlyPlans = _plans.AsReadOnly();
		}

		public string AccountId { get; }

		public NeedsState Needs { get; }

		public bool HasPosition { get; private set; }

		public WorldPosition Position { get; private set; }

		public IReadOnlyDictionary<string, int> SkillLevels => _readOnlySkillLevels;

		public string HomeId { get; private set; }

		public IReadOnlyList<string> Plans => _readOnlyPlans;

		public bool HasNextObligation { get; private set; }

		public long NextObligationTick { get; private set; }

		public string LastAutonomyActionId { get; private set; }

		public long LastAutonomyActionTick { get; private set; }

		public bool HasAutonomyAction { get; private set; }

		public string LastAutonomyTargetId { get; private set; }

		public string LastAutonomySlotId { get; private set; }

		public long LastAutonomyEvaluationTick { get; private set; }

		public bool HasAutonomyEvaluation { get; private set; }

		public void SetInitialPosition(WorldPosition position)
		{
			if (HasPosition)
			{
				return;
			}

			Position = position;
			HasPosition = true;
		}

		public void SetPosition(WorldPosition position)
		{
			Position = position;
			HasPosition = true;
		}

		public void SetSkillLevel(string skillId, int level)
		{
			if (string.IsNullOrWhiteSpace(skillId))
			{
				throw new ArgumentException("Skill id must not be empty.", nameof(skillId));
			}

			if (level < 0 || level > 100)
			{
				throw new ArgumentOutOfRangeException(nameof(level), "Skill level must be between 0 and 100.");
			}

			_skillLevels[skillId] = level;
		}

		public void SetHome(string homeId)
		{
			if (homeId != null && string.IsNullOrWhiteSpace(homeId))
			{
				throw new ArgumentException("Home id must be null or a non-empty id.", nameof(homeId));
			}

			HomeId = homeId;
		}

		public void SetPlans(IEnumerable<string> planIds)
		{
			if (planIds == null)
			{
				throw new ArgumentNullException(nameof(planIds));
			}

			List<string> replacement = new List<string>();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

			foreach (string planId in planIds)
			{
				if (string.IsNullOrWhiteSpace(planId) || !seen.Add(planId))
				{
					throw new ArgumentException("Plan ids must be non-empty and unique.", nameof(planIds));
				}

				replacement.Add(planId);
			}

			_plans = replacement;
			_readOnlyPlans = _plans.AsReadOnly();
		}

		public void SetNextObligation(long dueTick)
		{
			if (dueTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(dueTick), "Obligation tick must not be negative.");
			}

			HasNextObligation = true;
			NextObligationTick = dueTick;
		}

		public void ClearNextObligation()
		{
			HasNextObligation = false;
			NextObligationTick = 0;
		}

		public void RecordAutonomyAction(string actionId, string targetId, string slotId, long tick)
		{
			if (string.IsNullOrWhiteSpace(actionId) || string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(slotId))
			{
				throw new ArgumentException("Action, target and slot ids must not be empty.");
			}

			if (tick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tick), "Tick must not be negative.");
			}

			LastAutonomyActionId = actionId;
			LastAutonomyTargetId = targetId;
			LastAutonomySlotId = slotId;
			LastAutonomyActionTick = tick;
			HasAutonomyAction = true;
		}

		public void RecordAutonomyEvaluation(long tick)
		{
			if (tick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tick), "Tick must not be negative.");
			}

			LastAutonomyEvaluationTick = tick;
			HasAutonomyEvaluation = true;
		}

		public void ResetAutonomyEvaluation()
		{
			LastAutonomyEvaluationTick = 0;
			HasAutonomyEvaluation = false;
		}

		internal CharacterStateSnapshot CaptureSnapshot()
		{
			List<string> skillIds = new List<string>(_skillLevels.Keys);
			skillIds.Sort(StringComparer.Ordinal);
			SkillLevelSnapshot[] skills = new SkillLevelSnapshot[skillIds.Count];

			for (int index = 0; index < skillIds.Count; index++)
			{
				string skillId = skillIds[index];
				skills[index] = new SkillLevelSnapshot { SkillId = skillId, Level = _skillLevels[skillId] };
			}

			return new CharacterStateSnapshot
			{
				AccountId = AccountId,
				Needs = Needs.CaptureSnapshot(),
				HasPosition = HasPosition,
				PositionX = Position.X,
				PositionY = Position.Y,
				PositionZ = Position.Z,
				Skills = skills,
				HomeId = HomeId,
				Plans = _plans.ToArray(),
				HasNextObligation = HasNextObligation,
				NextObligationTick = NextObligationTick,
				LastAutonomyActionId = LastAutonomyActionId,
				LastAutonomyActionTick = LastAutonomyActionTick,
				HasAutonomyAction = HasAutonomyAction,
				LastAutonomyTargetId = LastAutonomyTargetId,
				LastAutonomySlotId = LastAutonomySlotId,
				LastAutonomyEvaluationTick = LastAutonomyEvaluationTick,
				HasAutonomyEvaluation = HasAutonomyEvaluation
			};
		}

		internal static bool TryRestoreSnapshot(NeedsRules needsRules, CharacterStateSnapshot snapshot, out CharacterState state)
		{
			state = null;

			if (needsRules == null || snapshot == null || snapshot.Needs == null || snapshot.Skills == null || snapshot.Plans == null)
			{
				return false;
			}

			CharacterState restored;

			try
			{
				restored = new CharacterState(snapshot.AccountId, new NeedsState(needsRules));
			}
			catch (ArgumentException)
			{
				return false;
			}

			if (!restored.Needs.RestoreSnapshot(snapshot.Needs))
			{
				return false;
			}

			if (snapshot.HasPosition)
			{
				try
				{
					restored.SetPosition(new WorldPosition(snapshot.PositionX, snapshot.PositionY, snapshot.PositionZ));
				}
				catch (ArgumentOutOfRangeException)
				{
					return false;
				}
			}

			HashSet<string> skillIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (SkillLevelSnapshot skill in snapshot.Skills)
			{
				if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId) || !skillIds.Add(skill.SkillId))
				{
					return false;
				}

				try
				{
					restored.SetSkillLevel(skill.SkillId, skill.Level);
				}
				catch (ArgumentException)
				{
					return false;
				}
			}

			try
			{
				string homeId = string.IsNullOrEmpty(snapshot.HomeId) ? null : snapshot.HomeId;
				restored.SetHome(homeId);
				restored.SetPlans(snapshot.Plans);

				if (snapshot.HasNextObligation)
				{
					restored.SetNextObligation(snapshot.NextObligationTick);
				}

				if (snapshot.HasAutonomyAction)
				{
					restored.RecordAutonomyAction(
						snapshot.LastAutonomyActionId,
						snapshot.LastAutonomyTargetId,
						snapshot.LastAutonomySlotId,
						snapshot.LastAutonomyActionTick);
				}

				if (snapshot.HasAutonomyEvaluation)
				{
					restored.RecordAutonomyEvaluation(snapshot.LastAutonomyEvaluationTick);
				}
			}
			catch (ArgumentException)
			{
				return false;
			}

			state = restored;

			return true;
		}
	}

	[Serializable]
	public sealed class CharacterStateSnapshot
	{
		public string AccountId;
		public NeedsStateSnapshot Needs;
		public bool HasPosition;
		public float PositionX;
		public float PositionY;
		public float PositionZ;
		public SkillLevelSnapshot[] Skills;
		public string HomeId;
		public string[] Plans;
		public bool HasNextObligation;
		public long NextObligationTick;
		public string LastAutonomyActionId;
		public long LastAutonomyActionTick;
		public bool HasAutonomyAction;
		public string LastAutonomyTargetId;
		public string LastAutonomySlotId;
		public long LastAutonomyEvaluationTick;
		public bool HasAutonomyEvaluation;
	}

	[Serializable]
	public sealed class SkillLevelSnapshot
	{
		public string SkillId;
		public int Level;
	}
}