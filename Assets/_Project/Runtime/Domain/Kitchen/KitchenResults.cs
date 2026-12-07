namespace LifeSim.Domain.Kitchen
{
	public enum TakeFoodStatus
	{
		Taken,
		NotInStock,
		HandsFull,
		UnknownFood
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
		MissingIngredients,
		DuplicateRun
	}

	public enum CookCommitStatus
	{
		Committed,
		AlreadyCommitted,
		NotRunning,
		MissingIngredients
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
