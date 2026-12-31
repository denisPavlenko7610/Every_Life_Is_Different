using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Housing;

namespace LifeSim.Gameplay.Actions
{
	public readonly struct ActionCommand
	{
		private readonly ReadOnlyCollection<ActionReservation> _reservations;

		public ActionCommand(string actorId, string targetId, string slotId, string actionId)
			: this(actorId, new[] { new ActionReservation(targetId, slotId) }, actionId, null, null)
		{
		}

		public ActionCommand(string actorId, string targetId, string slotId, string actionId, FoodPurchaseRequest purchaseRequest)
			: this(actorId, new[] { new ActionReservation(targetId, slotId) }, actionId, purchaseRequest, null)
		{
		}

		public ActionCommand(string actorId, IEnumerable<ActionReservation> reservations, string actionId)
			: this(actorId, reservations, actionId, null, null)
		{
		}

		public ActionCommand(string actorId, IEnumerable<ActionReservation> reservations, string actionId, FoodPurchaseRequest purchaseRequest)
			: this(actorId, reservations, actionId, purchaseRequest, null)
		{
		}

		public ActionCommand(
			string actorId,
			IEnumerable<ActionReservation> reservations,
			string actionId,
			FoodPurchaseRequest purchaseRequest,
			SocialActionRequest socialActionRequest,
			string recipeId = null,
			HomeLightMode light = HomeLightMode.Auto)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (string.IsNullOrWhiteSpace(actionId))
			{
				throw new ArgumentException("Action id must not be empty.", nameof(actionId));
			}

			if (purchaseRequest != null && actionId != FoodPurchaseRequest.ActionId)
			{
				throw new ArgumentException("Food purchase requests require the buy_food action.", nameof(purchaseRequest));
			}

			if (purchaseRequest != null && socialActionRequest != null)
			{
				throw new ArgumentException("An action cannot have both food and social requests.", nameof(socialActionRequest));
			}

			if (socialActionRequest != null && !SocialActionHandler.IsSocialActionId(actionId))
			{
				throw new ArgumentException("Social requests require a supported social action.", nameof(socialActionRequest));
			}

			if (!string.IsNullOrEmpty(recipeId) && !FoodActionHandler.IsRecipePreparationActionId(actionId))
			{
				throw new ArgumentException("A chosen recipe requires a preparation action.", nameof(recipeId));
			}

			if (!Enum.IsDefined(typeof(HomeLightMode), light) || light != HomeLightMode.Auto && actionId != ToggleLightActionId)
			{
				throw new ArgumentException("A light mode requires the toggle_light action.", nameof(light));
			}

			if (reservations == null)
			{
				throw new ArgumentNullException(nameof(reservations));
			}

			List<ActionReservation> copiedReservations = new List<ActionReservation>();
			HashSet<string> slotIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (ActionReservation reservation in reservations)
			{
				if (string.IsNullOrWhiteSpace(reservation.TargetId) || string.IsNullOrWhiteSpace(reservation.SlotId))
				{
					throw new ArgumentException("Reservation target and slot ids must not be empty.", nameof(reservations));
				}

				if (!slotIds.Add(reservation.SlotId))
				{
					throw new ArgumentException("Reservation slot ids must be unique.", nameof(reservations));
				}

				copiedReservations.Add(reservation);
			}

			if (copiedReservations.Count == 0)
			{
				throw new ArgumentException("At least one reservation is required.", nameof(reservations));
			}

			ActorId = actorId;
			_reservations = new ReadOnlyCollection<ActionReservation>(copiedReservations);
			TargetId = _reservations[0].TargetId;
			SlotId = _reservations[0].SlotId;
			ActionId = actionId;
			PurchaseRequest = purchaseRequest;
			SocialRequest = socialActionRequest;
			RecipeId = string.IsNullOrEmpty(recipeId) ? null : recipeId;
			Light = light;
		}

		public const string ToggleLightActionId = "toggle_light";

		public static ActionCommand CreateSocial(
			string actorId,
			IEnumerable<ActionReservation> reservations,
			string actionId,
			SocialActionRequest socialActionRequest)
		{
			if (socialActionRequest == null)
			{
				throw new ArgumentNullException(nameof(socialActionRequest));
			}

			return new ActionCommand(actorId, reservations, actionId, null, socialActionRequest);
		}

		public string ActorId { get; }

		public string TargetId { get; }

		public string SlotId { get; }

		public string ActionId { get; }

		public IReadOnlyList<ActionReservation> Reservations => _reservations;

		public FoodPurchaseRequest PurchaseRequest { get; }

		public SocialActionRequest SocialRequest { get; }

		public string RecipeId { get; }

		public HomeLightMode Light { get; }
	}

	public sealed class FoodPurchaseRequest
	{
		public const string ActionId = "buy_food";
		public const string GrocerySellerId = "external.grocery";

		public FoodPurchaseRequest(string sellerId, string storageId, string foodId, int quantity)
		{
			DefinitionValidation.RequireId(sellerId, nameof(sellerId));
			DefinitionValidation.RequireId(storageId, nameof(storageId));
			DefinitionValidation.RequireId(foodId, nameof(foodId));

			if (quantity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
			}

			SellerId = sellerId;
			StorageId = storageId;
			FoodId = foodId;
			Quantity = quantity;
		}

		public string SellerId { get; }

		public string StorageId { get; }

		public string FoodId { get; }

		public int Quantity { get; }

		public FoodPurchaseRequestSnapshot CaptureSnapshot()
		{
			return new FoodPurchaseRequestSnapshot
			{
				SellerId = SellerId,
				StorageId = StorageId,
				FoodId = FoodId,
				Quantity = Quantity
			};
		}

		public bool Matches(FoodPurchaseRequest other)
		{
			return other != null
				&& SellerId == other.SellerId
				&& StorageId == other.StorageId
				&& FoodId == other.FoodId
				&& Quantity == other.Quantity;
		}

		public static bool TryRestoreSnapshot(FoodPurchaseRequestSnapshot snapshot, out FoodPurchaseRequest request)
		{
			request = null;

			if (snapshot == null
				|| string.IsNullOrEmpty(snapshot.SellerId)
					&& string.IsNullOrEmpty(snapshot.StorageId)
					&& string.IsNullOrEmpty(snapshot.FoodId)
					&& snapshot.Quantity == 0)
			{
				return true;
			}

			try
			{
				request = new FoodPurchaseRequest(snapshot.SellerId, snapshot.StorageId, snapshot.FoodId, snapshot.Quantity);

				return true;
			}
			catch (ArgumentException)
			{
				return false;
			}
		}
	}

	public readonly struct ActionReservation
	{
		public ActionReservation(string targetId, string slotId)
		{
			if (string.IsNullOrWhiteSpace(targetId))
			{
				throw new ArgumentException("Target id must not be empty.", nameof(targetId));
			}

			if (string.IsNullOrWhiteSpace(slotId))
			{
				throw new ArgumentException("Slot id must not be empty.", nameof(slotId));
			}

			TargetId = targetId;
			SlotId = slotId;
		}

		public string TargetId { get; }

		public string SlotId { get; }
	}

	[Serializable]
	public sealed class ActionReservationSnapshot
	{
		public string TargetId;
		public string SlotId;
	}

	[Serializable]
	public sealed class FoodPurchaseRequestSnapshot
	{
		public string SellerId;
		public string StorageId;
		public string FoodId;
		public int Quantity;
	}
}
