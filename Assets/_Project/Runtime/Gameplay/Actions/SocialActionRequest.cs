using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Actions
{
	public enum SocialActionResponse
	{
		Unspecified,
		Accepted,
		Declined
	}

	public sealed class SocialActionRequest
	{
		private readonly string[] _targetActorIds;
		private readonly ReadOnlyCollection<string> _readOnlyTargetActorIds;

		public SocialActionRequest(
			IEnumerable<string> targetActorIds,
			string factId = null,
			string consentFactId = null,
			string phoneInstanceId = null,
			SocialActionResponse response = SocialActionResponse.Unspecified,
			NeedKind? helpNeed = null,
			string helpResourceId = null,
			string invitationLocationId = null,
			long? invitationTick = null)
		{
			if (targetActorIds == null)
			{
				throw new ArgumentNullException(nameof(targetActorIds));
			}

			if (!Enum.IsDefined(typeof(SocialActionResponse), response))
			{
				throw new ArgumentOutOfRangeException(nameof(response), "Unknown social response.");
			}

			if (helpNeed.HasValue && !Enum.IsDefined(typeof(NeedKind), helpNeed.Value))
			{
				throw new ArgumentOutOfRangeException(nameof(helpNeed), "Unknown help need.");
			}

			if (invitationTick.HasValue && invitationTick.Value < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(invitationTick), "Invitation tick must not be negative.");
			}

			if ((invitationLocationId == null) != !invitationTick.HasValue)
			{
				throw new ArgumentException("Invitation location and time must be provided together.");
			}

			_factId = ValidateOptionalId(factId, nameof(factId));
			_consentFactId = ValidateOptionalId(consentFactId, nameof(consentFactId));
			_phoneInstanceId = ValidateOptionalId(phoneInstanceId, nameof(phoneInstanceId));
			_helpResourceId = ValidateOptionalId(helpResourceId, nameof(helpResourceId));
			_invitationLocationId = ValidateOptionalId(invitationLocationId, nameof(invitationLocationId));
			_response = response;
			_helpNeed = helpNeed;
			_invitationTick = invitationTick;

			List<string> targets = new List<string>();
			HashSet<string> uniqueTargets = new HashSet<string>(StringComparer.Ordinal);

			foreach (string targetActorId in targetActorIds)
			{
				string target = ValidateOptionalId(targetActorId, nameof(targetActorIds));

				if (target == null || !uniqueTargets.Add(target))
				{
					throw new ArgumentException("Target actor ids must be non-empty and unique.", nameof(targetActorIds));
				}

				targets.Add(target);
			}

			if (targets.Count == 0)
			{
				throw new ArgumentException("At least one target actor is required.", nameof(targetActorIds));
			}

			_targetActorIds = targets.ToArray();
			_readOnlyTargetActorIds = Array.AsReadOnly(_targetActorIds);
		}

		private readonly string _factId;
		private readonly string _consentFactId;
		private readonly string _phoneInstanceId;
		private readonly SocialActionResponse _response;
		private readonly NeedKind? _helpNeed;
		private readonly string _helpResourceId;
		private readonly string _invitationLocationId;
		private readonly long? _invitationTick;

		public IReadOnlyList<string> TargetActorIds => _readOnlyTargetActorIds;

		public string FactId => _factId;

		public string ConsentFactId => _consentFactId;

		public string PhoneInstanceId => _phoneInstanceId;

		public SocialActionResponse Response => _response;

		public NeedKind? HelpNeed => _helpNeed;

		public string HelpResourceId => _helpResourceId;

		public string InvitationLocationId => _invitationLocationId;

		public long? InvitationTick => _invitationTick;

		public SocialActionRequestSnapshot CaptureSnapshot()
		{
			return new SocialActionRequestSnapshot
			{
				TargetActorIds = (string[])_targetActorIds.Clone(),
				FactId = _factId,
				ConsentFactId = _consentFactId,
				PhoneInstanceId = _phoneInstanceId,
				Response = _response,
				HasHelpNeed = _helpNeed.HasValue,
				HelpNeed = _helpNeed.GetValueOrDefault(),
				HelpResourceId = _helpResourceId,
				InvitationLocationId = _invitationLocationId,
				HasInvitationTick = _invitationTick.HasValue,
				InvitationTick = _invitationTick.GetValueOrDefault()
			};
		}

		public static bool TryRestoreSnapshot(SocialActionRequestSnapshot snapshot, out SocialActionRequest request)
		{
			request = null;

			if (snapshot == null || IsEmptySnapshot(snapshot))
			{
				return true;
			}

			if (snapshot.TargetActorIds == null
				|| snapshot.HasHelpNeed && !Enum.IsDefined(typeof(NeedKind), snapshot.HelpNeed)
				|| !snapshot.HasHelpNeed && snapshot.HelpNeed != default(NeedKind)
				|| !snapshot.HasInvitationTick && snapshot.InvitationTick != 0
				|| snapshot.HasInvitationTick != !string.IsNullOrWhiteSpace(snapshot.InvitationLocationId))
			{
				return false;
			}

			try
			{
				request = new SocialActionRequest(
					snapshot.TargetActorIds,
					NullIfEmpty(snapshot.FactId),
					NullIfEmpty(snapshot.ConsentFactId),
					NullIfEmpty(snapshot.PhoneInstanceId),
					snapshot.Response,
					snapshot.HasHelpNeed ? snapshot.HelpNeed : (NeedKind?)null,
					NullIfEmpty(snapshot.HelpResourceId),
					NullIfEmpty(snapshot.InvitationLocationId),
					snapshot.HasInvitationTick ? snapshot.InvitationTick : (long?)null);
			}
			catch (ArgumentException)
			{
				return false;
			}

			return true;
		}

		private static bool IsEmptySnapshot(SocialActionRequestSnapshot snapshot)
		{
			return (snapshot.TargetActorIds == null || snapshot.TargetActorIds.Length == 0)
				&& string.IsNullOrEmpty(snapshot.FactId)
				&& string.IsNullOrEmpty(snapshot.ConsentFactId)
				&& string.IsNullOrEmpty(snapshot.PhoneInstanceId)
				&& snapshot.Response == SocialActionResponse.Unspecified
				&& !snapshot.HasHelpNeed
				&& snapshot.HelpNeed == default(NeedKind)
				&& string.IsNullOrEmpty(snapshot.HelpResourceId)
				&& string.IsNullOrEmpty(snapshot.InvitationLocationId)
				&& !snapshot.HasInvitationTick
				&& snapshot.InvitationTick == 0;
		}

		private static string NullIfEmpty(string value)
		{
			return string.IsNullOrEmpty(value) ? null : value;
		}

		private static string ValidateOptionalId(string value, string parameterName)
		{
			if (value != null && string.IsNullOrWhiteSpace(value))
			{
				throw new ArgumentException("Optional ids must be null or non-empty.", parameterName);
			}

			return value;
		}
	}

	[Serializable]
	public sealed class SocialActionRequestSnapshot
	{
		public string[] TargetActorIds;
		public string FactId;
		public string ConsentFactId;
		public string PhoneInstanceId;
		public SocialActionResponse Response;
		public bool HasHelpNeed;
		public NeedKind HelpNeed;
		public string HelpResourceId;
		public string InvitationLocationId;
		public bool HasInvitationTick;
		public long InvitationTick;
	}
}