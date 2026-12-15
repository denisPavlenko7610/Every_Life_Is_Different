using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Gameplay.Relationships
{
	public readonly struct RelationshipChange
	{
		public RelationshipChange(int liking, int trust, int respect, int romanticInterest, int tension)
		{
			Liking = liking;
			Trust = trust;
			Respect = respect;
			RomanticInterest = romanticInterest;
			Tension = tension;
		}

		public int Liking { get; }

		public int Trust { get; }

		public int Respect { get; }

		public int RomanticInterest { get; }

		public int Tension { get; }
	}

	public readonly struct RelationshipApplicationResult
	{
		public RelationshipApplicationResult(RelationshipEdge edge, RelationshipChange appliedChange, int repeatIndex)
		{
			Edge = edge;
			AppliedChange = appliedChange;
			RepeatIndex = repeatIndex;
		}

		public RelationshipEdge Edge { get; }

		public RelationshipChange AppliedChange { get; }

		public int RepeatIndex { get; }
	}

	public sealed class RelationshipEdge
	{
		internal RelationshipEdge(
			string sourceActorId,
			string targetActorId,
			int liking,
			int trust,
			int respect,
			int romanticInterest,
			int tension,
			long lastContactTick,
			string lastInteractionId,
			int repeatCount)
		{
			SourceActorId = sourceActorId;
			TargetActorId = targetActorId;
			Liking = liking;
			Trust = trust;
			Respect = respect;
			RomanticInterest = romanticInterest;
			Tension = tension;
			LastContactTick = lastContactTick;
			LastInteractionId = lastInteractionId;
			RepeatCount = repeatCount;
		}

		public string SourceActorId { get; }

		public string TargetActorId { get; }

		public int Liking { get; }

		public int Trust { get; }

		public int Respect { get; }

		public int RomanticInterest { get; }

		public int Tension { get; }

		public long LastContactTick { get; }

		public string LastInteractionId { get; }

		public int RepeatCount { get; }
	}

	[Serializable]
	public sealed class RelationshipServiceSnapshot
	{
		public RelationshipEdgeSnapshot[] Edges;
	}

	[Serializable]
	public sealed class RelationshipEdgeSnapshot
	{
		public string SourceActorId;
		public string TargetActorId;
		public int Liking;
		public int Trust;
		public int Respect;
		public int RomanticInterest;
		public int Tension;
		public long LastContactTick;
		public string LastInteractionId;
		public int RepeatCount;
	}

	public sealed class RelationshipService
	{
		public const int RepeatWindowTicks = 60;
		private const int MaximumRepeatIndex = 31;

		private readonly CharacterRegistry _characters;
		private readonly List<RelationshipEdge> _edges = new List<RelationshipEdge>();
		private readonly IReadOnlyList<RelationshipEdge> _readOnlyEdges;

		public RelationshipService(CharacterRegistry characters)
		{
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_readOnlyEdges = _edges.AsReadOnly();
		}

		public IReadOnlyList<RelationshipEdge> All => _readOnlyEdges;

		public bool TryGet(string sourceActorId, string targetActorId, out RelationshipEdge edge)
		{
			int index = FindEdgeIndex(_edges, sourceActorId, targetActorId);
			edge = index < 0 ? null : _edges[index];

			return edge != null;
		}

		public RelationshipApplicationResult ApplyInteraction(
			string sourceActorId,
			string targetActorId,
			string interactionId,
			long gameTick,
			RelationshipChange change)
		{
			ValidateInteraction(sourceActorId, targetActorId, interactionId, gameTick);

			int edgeIndex = FindEdgeIndex(_edges, sourceActorId, targetActorId);
			RelationshipEdge previous = edgeIndex < 0 ? null : _edges[edgeIndex];

			if (previous != null && gameTick < previous.LastContactTick)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Relationship time must not move backwards.");
			}

			int repeatIndex = 0;

			if (previous != null
				&& previous.LastInteractionId == interactionId
				&& gameTick - previous.LastContactTick <= RepeatWindowTicks)
			{
				repeatIndex = previous.RepeatCount < MaximumRepeatIndex ? previous.RepeatCount + 1 : MaximumRepeatIndex;
			}

			RelationshipChange appliedChange = ScaleChange(change, repeatIndex);
			RelationshipEdge updated = new RelationshipEdge(
				sourceActorId,
				targetActorId,
				AddAndClamp(previous == null ? 0 : previous.Liking, appliedChange.Liking, -100, 100),
				AddAndClamp(previous == null ? 0 : previous.Trust, appliedChange.Trust, 0, 100),
				AddAndClamp(previous == null ? 0 : previous.Respect, appliedChange.Respect, 0, 100),
				AddAndClamp(previous == null ? 0 : previous.RomanticInterest, appliedChange.RomanticInterest, 0, 100),
				AddAndClamp(previous == null ? 0 : previous.Tension, appliedChange.Tension, 0, 100),
				gameTick,
				interactionId,
				repeatIndex);

			if (edgeIndex < 0)
			{
				InsertSorted(_edges, updated);
			}
			else
			{
				_edges[edgeIndex] = updated;
			}

			return new RelationshipApplicationResult(updated, appliedChange, repeatIndex);
		}

		public RelationshipServiceSnapshot CaptureSnapshot()
		{
			RelationshipEdgeSnapshot[] edges = new RelationshipEdgeSnapshot[_edges.Count];

			for (int index = 0; index < _edges.Count; index++)
			{
				RelationshipEdge edge = _edges[index];
				edges[index] = new RelationshipEdgeSnapshot
				{
					SourceActorId = edge.SourceActorId,
					TargetActorId = edge.TargetActorId,
					Liking = edge.Liking,
					Trust = edge.Trust,
					Respect = edge.Respect,
					RomanticInterest = edge.RomanticInterest,
					Tension = edge.Tension,
					LastContactTick = edge.LastContactTick,
					LastInteractionId = edge.LastInteractionId,
					RepeatCount = edge.RepeatCount
				};
			}

			return new RelationshipServiceSnapshot { Edges = edges };
		}

		public bool TryRestoreSnapshot(RelationshipServiceSnapshot snapshot, long currentTick)
		{
			if (snapshot == null || snapshot.Edges == null || currentTick < 0 || _edges.Count > 0)
			{
				return false;
			}

			List<RelationshipEdge> restored = new List<RelationshipEdge>(snapshot.Edges.Length);

			foreach (RelationshipEdgeSnapshot saved in snapshot.Edges)
			{
				if (saved == null
					|| !IsValidActorPair(saved.SourceActorId, saved.TargetActorId)
					|| !_characters.Contains(saved.SourceActorId)
					|| !_characters.Contains(saved.TargetActorId)
					|| string.IsNullOrWhiteSpace(saved.LastInteractionId)
					|| saved.LastContactTick < 0
					|| saved.LastContactTick > currentTick
					|| saved.RepeatCount < 0 || saved.RepeatCount > MaximumRepeatIndex
					|| !IsMetricInRange(saved.Liking, -100, 100)
					|| !IsMetricInRange(saved.Trust, 0, 100)
					|| !IsMetricInRange(saved.Respect, 0, 100)
					|| !IsMetricInRange(saved.RomanticInterest, 0, 100)
					|| !IsMetricInRange(saved.Tension, 0, 100)
					|| FindEdgeIndex(restored, saved.SourceActorId, saved.TargetActorId) >= 0)
				{
					return false;
				}

				InsertSorted(restored, new RelationshipEdge(
					saved.SourceActorId,
					saved.TargetActorId,
					saved.Liking,
					saved.Trust,
					saved.Respect,
					saved.RomanticInterest,
					saved.Tension,
					saved.LastContactTick,
					saved.LastInteractionId,
					saved.RepeatCount));
			}

			_edges.AddRange(restored);

			return true;
		}

		private void ValidateInteraction(string sourceActorId, string targetActorId, string interactionId, long gameTick)
		{
			if (!IsValidActorPair(sourceActorId, targetActorId))
			{
				throw new ArgumentException("Relationship endpoints must be two distinct actor ids.");
			}

			if (!_characters.Contains(sourceActorId) || !_characters.Contains(targetActorId))
			{
				throw new ArgumentException("Relationship endpoints must reference registered characters.");
			}

			if (string.IsNullOrWhiteSpace(interactionId))
			{
				throw new ArgumentException("Interaction id must not be empty.", nameof(interactionId));
			}

			if (gameTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Game tick must not be negative.");
			}
		}

		private static RelationshipChange ScaleChange(RelationshipChange change, int repeatIndex)
		{
			if (repeatIndex >= MaximumRepeatIndex)
			{
				return new RelationshipChange(0, 0, 0, 0, 0);
			}

			int divisor = 1 << repeatIndex;

			return new RelationshipChange(
				change.Liking / divisor,
				change.Trust / divisor,
				change.Respect / divisor,
				change.RomanticInterest / divisor,
				change.Tension / divisor);
		}

		private static int FindEdgeIndex(List<RelationshipEdge> edges, string sourceActorId, string targetActorId)
		{
			for (int index = 0; index < edges.Count; index++)
			{
				RelationshipEdge edge = edges[index];

				if (edge.SourceActorId == sourceActorId && edge.TargetActorId == targetActorId)
				{
					return index;
				}
			}

			return -1;
		}

		private static void InsertSorted(List<RelationshipEdge> edges, RelationshipEdge edge)
		{
			for (int index = 0; index < edges.Count; index++)
			{
				int comparison = Compare(edges[index], edge);

				if (comparison > 0)
				{
					edges.Insert(index, edge);

					return;
				}
			}

			edges.Add(edge);
		}

		private static int Compare(RelationshipEdge left, RelationshipEdge right)
		{
			int sourceComparison = string.CompareOrdinal(left.SourceActorId, right.SourceActorId);

			return sourceComparison != 0 ? sourceComparison : string.CompareOrdinal(left.TargetActorId, right.TargetActorId);
		}

		private static bool IsValidActorPair(string sourceActorId, string targetActorId)
		{
			return !string.IsNullOrWhiteSpace(sourceActorId)
				&& !string.IsNullOrWhiteSpace(targetActorId)
				&& sourceActorId != targetActorId;
		}

		private static bool IsMetricInRange(int value, int minimum, int maximum)
		{
			return value >= minimum && value <= maximum;
		}

		private static int AddAndClamp(int current, int delta, int minimum, int maximum)
		{
			long value = (long)current + delta;

			return value < minimum ? minimum : value > maximum ? maximum : (int)value;
		}
	}
}