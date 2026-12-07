namespace LifeSim.Application.Text
{
	public static class TextKeys
	{
		private const string ActionPrefix = "action.";
		private const string ItemPrefix = "item.";
		private const string NameSuffix = ".name";

		public static string ActionName(string actionId)
		{
			return ActionPrefix + actionId + NameSuffix;
		}

		public static string ItemName(string itemId)
		{
			return ItemPrefix + itemId + NameSuffix;
		}
	}
}
