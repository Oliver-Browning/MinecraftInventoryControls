using System.Collections.Generic;
using MinecraftInventoryControls.Common.Configs;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace MinecraftInventoryControls.Common.Players
{
	/// <summary>
	/// Minecraft-style inventory controls. All logic runs on the local client; changes to world chests
	/// are sent with the vanilla chest-slot sync message, and the player's own inventory is synced by vanilla.
	/// </summary>
	public class InventoryControlsPlayer : ModPlayer
	{
		private const int HotbarSize = 10;
		private const int MainInventoryEnd = 50; // slots 0-49; 50-53 are coins, 54-57 are ammo

		// Hotbar slot selected at the start of this tick, so a swap key press doesn't also change the held item.
		private int selectedItemAtTickStart;
		// Draw can run more than once per update; only handle each key press once.
		private uint lastSwapTick = uint.MaxValue;

		public override void PreUpdate()
		{
			if (Player.whoAmI == Main.myPlayer)
				selectedItemAtTickStart = Player.selectedItem;
		}

		// ---------------------------------------------------------------- Number-key hotbar swap

		public override bool HoverSlot(Item[] inventory, int context, int slot)
		{
			if (Player.whoAmI != Main.myPlayer)
				return false;

			TryHotbarSwap(inventory, context, slot);
			return SetShiftClickCursor(inventory, context, slot);
		}

		private void TryHotbarSwap(Item[] inventory, int context, int slot)
		{
			if (!ControlsConfig.Instance.EnableHotbarSwap)
				return;

			if (!IsSupportedSlot(inventory, context, slot) || !Main.mouseItem.IsAir || IsTyping())
				return;

			int hotbarIndex = GetJustPressedHotbarKey();
			if (hotbarIndex < 0 || lastSwapTick == Main.GameUpdateCount)
				return;

			lastSwapTick = Main.GameUpdateCount;

			// Vanilla already reacted to the number key this tick by changing the held item. Undo that.
			Player.selectedItem = selectedItemAtTickStart;

			bool fromPlayerInventory = inventory == Player.inventory;
			if (fromPlayerInventory && slot == hotbarIndex)
				return;

			Item hovered = inventory[slot];
			Item hotbar = Player.inventory[hotbarIndex];
			if (hovered.IsAir && hotbar.IsAir)
				return;

			inventory[slot] = hotbar;
			Player.inventory[hotbarIndex] = hovered;

			if (!fromPlayerInventory)
				inventory[slot].favorited = false; // Items in chests can't be favorited.

			AfterTransfer();
			if (context == ItemSlot.Context.ChestItem)
				SyncChestSlot(slot);
		}

		private static int GetJustPressedHotbarKey()
		{
			var t = PlayerInput.Triggers.JustPressed;
			bool[] keys = {
				t.Hotbar1, t.Hotbar2, t.Hotbar3, t.Hotbar4, t.Hotbar5,
				t.Hotbar6, t.Hotbar7, t.Hotbar8, t.Hotbar9, t.Hotbar10
			};
			for (int i = 0; i < keys.Length; i++) {
				if (keys[i])
					return i;
			}
			return -1;
		}

		private static bool IsTyping() =>
			Main.drawingPlayerChat || Main.editSign || Main.editChest || PlayerInput.WritingText;

		// ---------------------------------------------------------------- Shift-click transfer

		/// <summary>Shows the chest/inventory transfer cursor instead of vanilla's trash can while shift is held.</summary>
		private bool SetShiftClickCursor(Item[] inventory, int context, int slot)
		{
			if (!ControlsConfig.Instance.EnableShiftClick || !ItemSlot.ShiftInUse)
				return false;

			if (!IsSupportedSlot(inventory, context, slot) || !Main.mouseItem.IsAir || inventory[slot].IsAir)
				return false;

			if (inventory != Player.inventory)
				Main.cursorOverride = CursorOverrideID.ChestToInventory;
			else if (GetOpenContainer() != null)
				Main.cursorOverride = CursorOverrideID.InventoryToChest;
			else
				Main.cursorOverride = CursorOverrideID.DefaultCursor;

			return true;
		}

		public override bool ShiftClickSlot(Item[] inventory, int context, int slot)
		{
			if (!ControlsConfig.Instance.EnableShiftClick || Player.whoAmI != Main.myPlayer)
				return false;

			if (!IsSupportedSlot(inventory, context, slot) || !Main.mouseItem.IsAir)
				return false;

			Item item = inventory[slot];
			if (item.IsAir)
				return true; // Nothing to move, and don't let vanilla trash anything.

			// Keep vanilla behavior for favorited items in the inventory (they're protected from moving).
			if (item.favorited && inventory == Player.inventory)
				return true;

			Item[] container = GetOpenContainer();
			var changedContainerSlots = new List<int>();
			int stackBefore = item.stack;

			if (inventory == Player.inventory) {
				if (container != null) {
					// Inventory -> open chest.
					MoveInto(item, container, Range(0, container.Length), changedContainerSlots, intoContainer: true);
				}
				else if (slot < HotbarSize) {
					// Hotbar -> main inventory.
					MoveInto(item, Player.inventory, Range(HotbarSize, MainInventoryEnd), null, intoContainer: false);
				}
				else {
					// Main inventory -> hotbar.
					MoveInto(item, Player.inventory, Range(0, HotbarSize), null, intoContainer: false);
				}
			}
			else {
				// Chest -> player inventory.
				MoveInto(item, Player.inventory, Range(0, MainInventoryEnd), null, intoContainer: false);
			}

			if (item.IsAir || item.stack != stackBefore) {
				if (item.IsAir)
					inventory[slot].TurnToAir();

				AfterTransfer();

				if (context == ItemSlot.Context.ChestItem)
					SyncChestSlot(slot);
				if (Player.chest >= 0) {
					foreach (int i in changedContainerSlots)
						SyncChestSlot(i);
				}
			}

			return true;
		}

		/// <summary>Fills matching stacks first, then empty slots, in the given order. Leaves whatever doesn't fit in <paramref name="source"/>.</summary>
		private static void MoveInto(Item source, Item[] destination, IEnumerable<int> order, List<int> changed, bool intoContainer)
		{
			var slots = new List<int>(order);

			foreach (int i in slots) {
				if (source.IsAir)
					return;

				Item dest = destination[i];
				if (dest.IsAir || dest.type != source.type || dest.stack >= dest.maxStack)
					continue;

				if (ItemLoader.TryStackItems(dest, source, out int moved) && moved > 0) {
					if (source.stack <= 0)
						source.TurnToAir();
					changed?.Add(i);
				}
			}

			foreach (int i in slots) {
				if (source.IsAir)
					return;

				if (!destination[i].IsAir)
					continue;

				Item moved = source.Clone();
				if (intoContainer)
					moved.favorited = false;
				destination[i] = moved;
				source.TurnToAir();
				changed?.Add(i);
			}
		}

		private static IEnumerable<int> Range(int start, int end)
		{
			for (int i = start; i < end; i++)
				yield return i;
		}

		// ---------------------------------------------------------------- Shared helpers

		/// <summary>Only plain inventory slots (not coins/ammo/equipment) and chest or bank slots.</summary>
		private bool IsSupportedSlot(Item[] inventory, int context, int slot)
		{
			if (inventory == Player.inventory)
				return context == ItemSlot.Context.InventoryItem && slot >= 0 && slot < MainInventoryEnd;

			return context == ItemSlot.Context.ChestItem || context == ItemSlot.Context.BankItem;
		}

		/// <summary>The item array of the chest, Piggy Bank, Safe, Defender's Forge or Void Vault the player has open, or null.</summary>
		private Item[] GetOpenContainer()
		{
			int chest = Player.chest;
			if (chest >= 0)
				return Main.chest[chest]?.item;

			return chest switch {
				-2 => Player.bank.item,
				-3 => Player.bank2.item,
				-4 => Player.bank3.item,
				-5 => Player.bank4.item,
				_ => null
			};
		}

		private static void AfterTransfer()
		{
			SoundEngine.PlaySound(SoundID.Grab);
			Recipe.FindRecipes();
		}

		/// <summary>Tells the server about a changed slot in a world chest. Banks are part of the player and sync on their own.</summary>
		private void SyncChestSlot(int chestSlot)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && Player.chest >= 0)
				NetMessage.SendData(MessageID.SyncChestItem, -1, -1, null, Player.chest, chestSlot);
		}
	}
}
