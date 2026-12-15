using System;

namespace LifeSim.Editor.Simulation
{
	public sealed class HeadlessSimulationVersionInfo
	{
		public HeadlessSimulationVersionInfo(string buildVersion, string unityVersion, string contentFingerprint)
		{
			BuildVersion = buildVersion ?? string.Empty;
			UnityVersion = unityVersion ?? string.Empty;
			ContentFingerprint = contentFingerprint ?? string.Empty;
		}

		public string BuildVersion { get; }

		public string UnityVersion { get; }

		public string ContentFingerprint { get; }
	}

	[Serializable]
	public sealed class HeadlessSimulationRunReport
	{
		public const int CurrentFingerprintVersion = 1;

		public string Status;
		public string BuildVersion;
		public string UnityVersion;
		public string GeneratorVersion;
		public string ContentFingerprint;
		public int SaveSchemaVersion;
		public int RandomAlgorithmVersion;
		public int FingerprintVersion;
		public HeadlessSimulationScenario Configuration;
		public long StartTick;
		public long TargetTick;
		public long EndTick;
		public int SimulatedDays;
		public string InitialStateFingerprint;
		public string StateFingerprint;
		public double ElapsedSeconds;
		public double TicksPerSecond;
		public double GameDaysPerSecond;
		public string RouteModel;
		public string VisualVerificationStatus;
		public HeadlessSimulationMetrics Metrics;
		public HeadlessTraceCommandResult[] CommandTrace;
		public HeadlessSimulationFailure[] Failures;
	}

	[Serializable]
	public sealed class HeadlessSimulationMetrics
	{
		public int CharacterCount;
		public int CompletedActionCount;
		public int FailedActionCount;
		public int CancelledActionCount;
		public int CommittedEffectCount;
		public int ActiveActionCount;
		public long DiscardedTicks;
		public int CommandCount;
	}

	[Serializable]
	public sealed class HeadlessTraceCommandResult
	{
		public long Tick;
		public HeadlessTraceCommandKind Kind;
		public string ActorId;
		public string Status;
		public string Outcome;
		public string ExecutionId;
		public string FailureCode;
	}

	[Serializable]
	public sealed class HeadlessSimulationFailure
	{
		public long Tick;
		public string Code;
		public string Details;
	}
}