using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace MinecraftInventoryControls.Common.Configs
{
	public class ControlsConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		public static ControlsConfig Instance => ModContent.GetInstance<ControlsConfig>();

		[DefaultValue(true)]
		public bool EnableHotbarSwap;

		[DefaultValue(true)]
		public bool EnableShiftClick;
	}
}
