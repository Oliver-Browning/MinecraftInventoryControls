# Minecraft Inventory Controls (tModLoader 1.4.4)

Minecraft-style inventory controls for Terraria.

- **Number-key hotbar swap:** with the inventory open, hover over any inventory, chest or bank slot and press a hotbar key (1 to 0, or whatever you've bound) to swap that item with the matching hotbar slot. Your held item doesn't change.
- **Shift-click transfer:** shift-click a stack to move it to the other side. Chest to inventory, inventory to chest, or (no chest open) hotbar to main inventory and back. Matching stacks fill first, then empty slots; anything that doesn't fit stays put. Replaces vanilla shift-click to trash. Favorited items stay put.

Both are toggles under Settings > Mod Configuration > Minecraft Inventory Controls.

The mod is client-side (`side = Client`), so it works on servers that don't have it installed. World chest changes go through vanilla's chest-slot sync message, and your inventory and banks sync the normal vanilla way.

## Install and build

1. Copy this whole `MinecraftInventoryControls` folder into
   `Documents/My Games/Terraria/tModLoader/ModSources/`.
2. Start tModLoader, go to Workshop > Develop Mods, and click **Build + Reload** next to Minecraft Inventory Controls.
3. If the build fails, copy the error text back to Claude.

## Test checklist

Single player:
- [ ] Open inventory, hover a main-inventory item, press 3. It swaps with hotbar slot 3 and your held item doesn't change.
- [ ] Hover a hotbar item, press another number. The two hotbar slots swap.
- [ ] Open a chest, hover a chest item, press 1. It swaps with hotbar slot 1.
- [ ] Same in a Piggy Bank or Safe.
- [ ] Shift-click a stack in a chest. It goes to your inventory, topping up matching stacks first.
- [ ] Shift-click a stack in your inventory with a chest open. It goes into the chest.
- [ ] With no chest open, shift-click a hotbar item (goes to main inventory) and a main-inventory item (goes to hotbar).
- [ ] Fill your inventory, then shift-click a big chest stack. Only what fits moves; the rest stays in the chest.
- [ ] Favorite an item and shift-click it. It doesn't move.
- [ ] Turn each toggle off in the config. Vanilla behavior comes back (shift-click trashes, numbers select hotbar).
- [ ] Type in chat or rename a chest while hovering a slot. Number keys don't swap.

Multiplayer (host + a second client, or a dedicated server):
- [ ] Player A moves items into and out of a chest with both features. Player B opens the same chest after A closes it and sees the same contents.
- [ ] Reconnect / restart the server. Nothing duplicated or lost.
- [ ] Join a server that doesn't have the mod installed. Features still work.
