namespace LifeSim.Domain.Economy
{
	public enum PostStatus
	{
		Posted,
		AlreadyPosted,
		IdConflict,
		UnknownAccount,
		InsufficientFunds,
		LimitExceeded
	}

	public readonly struct PostResult
	{
		public PostResult(PostStatus status)
		{
			Status = status;
		}

		public PostStatus Status { get; }

		public bool IsApplied => Status == PostStatus.Posted;
	}
}
