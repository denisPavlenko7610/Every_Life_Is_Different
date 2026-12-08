namespace LifeSim.Gameplay.Content
{
	public static class ContentTextKeys
	{
		public const string NameField = "name";
		public const string DescriptionField = "description";

		public static string Name(string prefix, string id)
		{
			return Field(prefix, id, NameField);
		}

		public static string Field(string prefix, string id, string field)
		{
			DefinitionValidation.RequireId(prefix, nameof(prefix));
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireId(field, nameof(field));

			return prefix + "." + id + "." + field;
		}
	}
}
