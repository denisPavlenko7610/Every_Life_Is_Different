using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Presentation.Interaction;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class KitchenChoiceBuilder
	{
		private const string CostKey = "menu.cost";
		private const string AmountArgument = "amount";
		private const string InStockKey = "kitchen.in_stock";
		private const string CountArgument = "number";
		private const string FoodTextPrefix = "food";
		private const string RecipeTextPrefix = "recipe";
		private const string MetaSeparator = "  ";
		private const string IngredientSeparator = ", ";

		private readonly TextService _text;
		private readonly ActionService _service;
		private readonly GameSession _session;
		private readonly ActionMenuTexts _texts;
		private readonly KitchenMenu _kitchenMenu;

		public KitchenChoiceBuilder(TextService text, ActionService service, GameSession session, ActionMenuTexts texts)
		{
			_text = text;
			_service = service;
			_session = session;
			_texts = texts;
			_kitchenMenu = new KitchenMenu(session);
		}

		public List<MenuChoice> For(InteractionPoint point, ActionDefinitionAsset action)
		{
			ActionCommand command = InteractionRequests.Command(_session.ControlledActorId, point, action);
			List<MenuChoice> choices = new List<MenuChoice>();

			if (action.Id == FoodPurchaseRequest.ActionId)
			{
				foreach (PurchaseOption option in _kitchenMenu.Purchases(command.ActorId, command.TargetId))
				{
					choices.Add(Purchase(command, option));
				}

				return choices;
			}

			foreach (RecipeOption option in _kitchenMenu.Recipes(command))
			{
				choices.Add(Recipe(command, option.Recipe));
			}

			return choices;
		}

		private MenuChoice Purchase(ActionCommand command, PurchaseOption option)
		{
			ActionCommand purchase = string.IsNullOrEmpty(option.StorageId)
				? command
				: KitchenMenu.Buy(command, option.FoodId, option.StorageId);
			string accountId = _session.Characters.Get(command.ActorId).AccountId;

			return new MenuChoice(
				purchase,
				_text.Get(ContentTextKeys.Name(FoodTextPrefix, option.FoodId)),
				() => _text.Format(CostKey, new TextArguments().Money(AmountArgument, option.Price)) + MetaSeparator
					+ _text.Format(InStockKey, new TextArguments().Integer(CountArgument, option.Stored)),
				() => KitchenReasons.For(string.IsNullOrEmpty(option.StorageId)
					? BuyStatus.UnknownStorage
					: _session.Kitchen.CanBuy(accountId, option.StorageId, option.FoodId, 1, _session.Settings.Edition)));
		}

		private MenuChoice Recipe(ActionCommand command, RecipeDefinition recipe)
		{
			ActionCommand cook = KitchenMenu.Cook(command, recipe.Id);
			List<string> ingredients = new List<string>();

			foreach (RecipeIngredient ingredient in recipe.Ingredients)
			{
				ingredients.Add(_text.Get(ContentTextKeys.Name(FoodTextPrefix, ingredient.FoodId)) + " ×" + ingredient.Quantity);
			}

			string details = string.Join(IngredientSeparator, ingredients) + "\n" + _texts.Duration((int)recipe.Minutes);

			return new MenuChoice(
				cook,
				_text.Get(ContentTextKeys.Name(RecipeTextPrefix, recipe.Id)),
				() => details,
				() => KitchenReasons.For(_service.CookFailureOf(cook)));
		}
	}
}
