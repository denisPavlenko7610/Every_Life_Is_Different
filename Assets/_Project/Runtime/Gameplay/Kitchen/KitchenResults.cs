namespace LifeSim.Gameplay.Kitchen
{
	public enum TakeFoodStatus
	{
		Taken,
		NotInStock,
		HandsFull,
		UnknownFood,
		UnknownStorage
	}

	public enum PutBackStatus
	{
		PutBack,
		NothingCarried,
		UnknownStorage,
		StorageFull
	}

	public enum BuyStatus
	{
		Bought,
		AlreadyBought,
		InsufficientFunds,
		UnknownFood,
		NotInEdition,
		NotForSale,
		UnknownAccount,
		UnknownStorage,
		StorageFull,
		IdConflict,
		LimitExceeded
	}

	public enum CookFailure
	{
		None,
		UnknownRecipe,
		NotInEdition,
		SkillTooLow,
		MissingEquipment,
		UnknownStorage,
		MissingIngredients,
		NoRoomForOutput,
		DuplicateRun,
		Unavailable
	}

	public enum CookCommitStatus
	{
		Committed,
		AlreadyCommitted,
		NotRunning,
		UnknownRun,
		TooEarly,
		MissingIngredients,
		NoRoomForOutput
	}

	public enum FoodSituation
	{
		HasFood,
		CanBuyCheap,
		NoFoodNoMoney
	}

	public readonly struct FoodAssessment
	{
		public FoodAssessment(FoodSituation situation, string cheapestFoodId)
		{
			Situation = situation;
			CheapestFoodId = cheapestFoodId;
		}

		public FoodSituation Situation { get; }

		public string CheapestFoodId { get; }
	}
}
