namespace LifeSim.Gameplay.Economy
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

	public enum OpenAccountStatus
	{
		Opened,
		AlreadyExists,
		IdConflict,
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
