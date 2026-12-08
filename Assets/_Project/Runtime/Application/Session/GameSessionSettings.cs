using System;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Session
{
	public sealed class GameSessionSettings
	{
		public GameSessionSettings(string playerActorId, string playerAccountId, int startHour, GameEdition edition, int autonomyCooldownTicks)
		{
			if (string.IsNullOrWhiteSpace(playerActorId))
			{
				throw new ArgumentException("Player actor id must not be empty.", nameof(playerActorId));
			}

			if (string.IsNullOrWhiteSpace(playerAccountId))
			{
				throw new ArgumentException("Player account id must not be empty.", nameof(playerAccountId));
			}

			if (startHour < 0 || startHour >= GameCalendar.HoursPerDay)
			{
				throw new ArgumentOutOfRangeException(nameof(startHour), "Start hour must be within one day.");
			}

			if (autonomyCooldownTicks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(autonomyCooldownTicks), "Autonomy cooldown must not be negative.");
			}

			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(nameof(edition), "Unknown game edition.");
			}

			PlayerActorId = playerActorId;
			PlayerAccountId = playerAccountId;
			StartHour = startHour;
			Edition = edition;
			AutonomyCooldownTicks = autonomyCooldownTicks;
		}

		public string PlayerActorId { get; }

		public string PlayerAccountId { get; }

		public int StartHour { get; }

		public GameEdition Edition { get; }

		public int AutonomyCooldownTicks { get; }
	}
}
